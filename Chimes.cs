using System;
using System.IO;
using System.Media;
using System.Windows.Media;

namespace ProcBell
{
    internal sealed class AudioPlayback : IDisposable
    {
        // SoundPlayer.Stop affects the whole process, including a newer alarm.
        private static SoundPlayer _currentSound;
        private SoundPlayer _soundPlayer;
        private MediaPlayer _mediaPlayer;
        private string _temporaryWave;
        private System.Windows.Forms.Timer _endTimer;

        private AudioPlayback(SoundPlayer player, TimeSpan duration, Action onEnded)
        {
            _currentSound = _soundPlayer = player;
            // SoundPlayer has no playback-completed event.
            if (onEnded != null)
            {
                _endTimer = new System.Windows.Forms.Timer
                {
                    Interval = (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(duration.TotalMilliseconds)))
                };
                _endTimer.Tick += delegate
                {
                    if (_endTimer == null) return;
                    _endTimer.Stop();
                    onEnded();
                };
                _endTimer.Start();
            }
        }

        private AudioPlayback(MediaPlayer player)
        {
            _mediaPlayer = player;
        }

        // Each loop needs its own player: SoundPlayer shares one channel with previews.
        public static AudioPlayback PlayLoop(bool preset, string source, int volume, Action failed)
        {
            var player = new MediaPlayer();
            var playback = new AudioPlayback(player);
            try
            {
                if (preset)
                {
                    // MediaPlayer needs a URI. Generate the wave once per alarm.
                    string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".wav");
                    using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                    using (var sound = Chimes.Create(source))
                    {
                        playback._temporaryWave = path;
                        sound.Stream.CopyTo(file);
                    }
                    source = path;
                }
                player.Volume = Chimes.GainFromPercent(volume);
                player.MediaFailed += delegate { if (playback._mediaPlayer != null) failed(); };
                player.MediaEnded += delegate
                {
                    if (playback._mediaPlayer == null) return;
                    if (!player.NaturalDuration.HasTimeSpan || player.NaturalDuration.TimeSpan <= TimeSpan.Zero)
                    {
                        failed();
                        return;
                    }
                    player.Position = TimeSpan.Zero;
                    player.Play();
                };
                player.Open(new Uri(Path.GetFullPath(source)));
                player.Play();
                return playback;
            }
            catch
            {
                playback.Dispose();
                throw;
            }
        }

        public static AudioPlayback PlayPreset(string key, int volumePercent, Action onEnded = null, bool loop = false)
        {
            SoundPlayer player = Chimes.Create(key, volumePercent);
            try
            {
                if (loop) player.PlayLooping();
                else player.Play();
                return new AudioPlayback(player, TimeSpan.FromSeconds(Chimes.PresetSeconds), onEnded);
            }
            catch
            {
                player.Dispose();
                throw;
            }
        }

        public static AudioPlayback PlayFile(string filePath, int volumePercent, Action<string> onError = null, Action<TimeSpan> onDurationReady = null, Action onEnded = null)
        {
            string ext = Path.GetExtension(filePath);
            if (string.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    TimeSpan? wavDur = Chimes.TryGetWavDuration(filePath);
                    if (wavDur.HasValue || onEnded == null)
                    {
                        SoundPlayer player = Chimes.CreateFromWav(filePath, volumePercent);
                        try
                        {
                            player.Play();
                        }
                        catch
                        {
                            player.Dispose();
                            throw;
                        }
                        if (wavDur.HasValue && onDurationReady != null)
                            onDurationReady(wavDur.Value);
                        return new AudioPlayback(player, wavDur.GetValueOrDefault(), onEnded);
                    }
                }
                catch
                {
                    // Fall back to MediaPlayer for non-PCM WAV files
                }
            }

            MediaPlayer mp = new MediaPlayer();
            AudioPlayback playback = new AudioPlayback(mp);
            if (onEnded != null)
                mp.MediaEnded += delegate { if (playback._mediaPlayer != null) onEnded(); };
            mp.Volume = Chimes.GainFromPercent(volumePercent);
            if (onDurationReady != null)
            {
                mp.MediaOpened += delegate
                {
                    if (mp.NaturalDuration.HasTimeSpan)
                    {
                        onDurationReady(mp.NaturalDuration.TimeSpan);
                    }
                };
            }
            if (onError != null)
            {
                mp.MediaFailed += delegate(object sender, ExceptionEventArgs e)
                {
                    if (playback._mediaPlayer == null) return;
                    string msg = (e != null && e.ErrorException != null) ? e.ErrorException.Message : "再生に失敗しました。";
                    onError(msg);
                };
            }
            mp.Open(new Uri(Path.GetFullPath(filePath), UriKind.Absolute));
            mp.Play();
            return playback;
        }

        public void Dispose()
        {
            if (_endTimer != null)
            {
                _endTimer.Dispose();
                _endTimer = null;
            }
            if (_soundPlayer != null)
            {
                try
                {
                    if (_currentSound == _soundPlayer)
                    {
                        _currentSound = null;
                        _soundPlayer.Stop();
                    }
                    _soundPlayer.Dispose();
                }
                catch
                {
                }
                _soundPlayer = null;
            }

            if (_mediaPlayer != null)
            {
                try
                {
                    _mediaPlayer.Stop();
                    _mediaPlayer.Close();
                }
                catch
                {
                }
                _mediaPlayer = null;
            }
            if (_temporaryWave != null)
            {
                try { File.Delete(_temporaryWave); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                _temporaryWave = null;
            }
        }
    }

    internal static class Chimes
    {
        public const string Default = "Default";
        public const int PresetSeconds = 3;
        internal sealed class Preset
        {
            public readonly string Key, Name;
            public readonly int[] Notes;
            public readonly double Step, Decay, Ratio, Mix;

            public Preset(string key, string name, int[] notes, double step, double decay, double ratio, double mix)
            {
                Key = key;
                Name = name;
                Notes = notes;
                Step = step;
                Decay = decay;
                Ratio = ratio;
                Mix = mix;
            }
        }

        // MIDI notes (0 = rest), seconds between strikes, decay, overtone ratio and strength.
        public static readonly Preset[] Presets = {
            new Preset(Default, "デフォルト", new[] { 65, 69, 72, 69, 77 }, .19, 9.0, 4.02, .43),
            new Preset("DigitalAlarm", "デフォルト2", new[] {
                79, 79, 79, 79, 0, 0, 79, 79, 79, 79
            }, .16, 1.5, 3.0, .22),
            new Preset("SoftSynth", "デフォルト3", new[] { 60, 67, 72 }, .16, 6.0, 2.0, .09)
        };

        public static Preset Find(string key)
        {
            if (string.Equals(key, "GlassBell", StringComparison.OrdinalIgnoreCase)) key = "DigitalAlarm";
            foreach (Preset preset in Presets)
                if (string.Equals(preset.Key, key, StringComparison.OrdinalIgnoreCase)) return preset;
            return Presets[0];
        }

        public static double GainFromPercent(int volumePercent)
        {
            int clamped = Math.Max(0, Math.Min(100, volumePercent));
            if (clamped == 0) return 0.0;
            if (clamped == 100) return 1.0;
            return Math.Pow(clamped / 100.0, 1.4);
        }

        public static SoundPlayer Create(string key, int volumePercent = 100)
        {
            Preset preset = Find(key);
            double gain = GainFromPercent(volumePercent);
            const int rate = 24000;
            const int count = rate * PresetSeconds;
            const int dataBytes = count * 2;
            MemoryStream stream = new MemoryStream(44 + dataBytes);
            using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, true))
            {
                writer.Write(0x46464952); // RIFF
                writer.Write(36 + dataBytes);
                writer.Write(0x45564157); // WAVE
                writer.Write(0x20746d66); // fmt
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(0x61746164); // data
                writer.Write(dataBytes);
                // Mix in small blocks rather than allocating a full double-precision track.
                double[] block = new double[2048];
                for (int offset = 0; offset < count; offset += block.Length)
                {
                    int length = Math.Min(block.Length, count - offset);
                    Array.Clear(block, 0, length);
                    for (int n = 0; gain > 0 && n < preset.Notes.Length; n++)
                    {
                        if (preset.Notes[n] == 0) continue;
                        int start = (int)(n * preset.Step * rate);
                        int end = preset.Key == "DigitalAlarm" ? Math.Min(count, start + rate / 10) : count;
                        if (start >= offset + length) break;
                        if (end <= offset) continue;
                        double pitch = 440 * Math.Pow(2, (preset.Notes[n] - 69) / 12.0);
                        int limit = Math.Min(end, offset + length);
                        for (int i = Math.Max(offset, start); i < limit; i++)
                        {
                            double t = (i - start) / (double)rate;
                            double envelope = Math.Min(1, t / .008) * Math.Exp(-preset.Decay * t);
                            envelope *= Math.Min(1, (end - i) / (.008 * rate));
                            double phase = 2 * Math.PI * pitch * t;
                            block[i - offset] += envelope * (Math.Sin(phase)
                                + preset.Mix * Math.Exp(-5 * t) * Math.Sin(phase * preset.Ratio));
                        }
                    }
                    for (int i = 0; i < length; i++)
                    {
                        double fade = Math.Min(1, (count - 1 - offset - i) / (.2 * rate));
                        writer.Write((short)(22000 * gain * fade * Math.Tanh(block[i])));
                    }
                }
            }
            stream.Position = 0;
            return new SoundPlayer(stream);
        }

        public static TimeSpan? TryGetWavDuration(string filePath)
        {
            try
            {
                using (FileStream fs = File.OpenRead(filePath))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (fs.Length < 44) return null;
                    if (br.ReadInt32() != 0x46464952) return null; // RIFF
                    br.ReadInt32();
                    if (br.ReadInt32() != 0x45564157) return null; // WAVE

                    int byteRate = 0;
                    int dataSize = -1;
                    while (fs.Position + 8 <= fs.Length)
                    {
                        int id = br.ReadInt32();
                        int size = br.ReadInt32();
                        if (size < 0 || fs.Position + size > fs.Length) break;

                        if (id == 0x20746d66 && size >= 16) // fmt
                        {
                            long start = fs.Position;
                            br.ReadInt16(); // format
                            br.ReadInt16(); // channels
                            br.ReadInt32(); // sampleRate
                            byteRate = br.ReadInt32();
                            fs.Position = start + size;
                        }
                        else if (id == 0x61746164) // data
                        {
                            dataSize = size;
                            fs.Position += size;
                        }
                        else
                        {
                            fs.Position += size;
                        }

                        if ((size & 1) != 0 && fs.Position < fs.Length) fs.Position++;
                        if (byteRate > 0 && dataSize >= 0) break;
                    }

                    if (byteRate > 0 && dataSize >= 0)
                    {
                        return TimeSpan.FromSeconds((double)dataSize / byteRate);
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public static SoundPlayer CreateFromWav(string filePath, int volumePercent)
        {
            int clamped = Math.Max(0, Math.Min(100, volumePercent));
            if (clamped >= 100)
            {
                return new SoundPlayer(filePath);
            }

            byte[] raw = File.ReadAllBytes(filePath);
            if (TryScalePcmWavInPlace(raw, GainFromPercent(clamped)))
            {
                return new SoundPlayer(new MemoryStream(raw, false));
            }
            return new SoundPlayer(filePath);
        }

        private static bool TryScalePcmWavInPlace(byte[] wav, double gain)
        {
            if (wav == null || wav.Length < 44) return false;
            if (BitConverter.ToInt32(wav, 0) != 0x46464952 || BitConverter.ToInt32(wav, 8) != 0x45564157)
                return false;

            short audioFormat = 0;
            short bitsPerSample = 0;
            int dataOffset = -1;
            int dataSize = 0;

            int pos = 12;
            while (pos + 8 <= wav.Length)
            {
                int id = BitConverter.ToInt32(wav, pos);
                int size = BitConverter.ToInt32(wav, pos + 4);
                pos += 8;
                if (size < 0 || size > wav.Length - pos) break;

                if (id == 0x20746d66 && size >= 16) // fmt
                {
                    audioFormat = BitConverter.ToInt16(wav, pos);
                    bitsPerSample = BitConverter.ToInt16(wav, pos + 14);
                }
                else if (id == 0x61746164) // data
                {
                    dataOffset = pos;
                    dataSize = size;
                }
                pos += size + (size & 1);
            }

            if (audioFormat != 1 || dataOffset < 0 || (bitsPerSample != 16 && bitsPerSample != 8))
                return false;

            int end = dataOffset + dataSize;
            if (bitsPerSample == 16)
            {
                for (int i = dataOffset; i + 1 < end; i += 2)
                {
                    short s = BitConverter.ToInt16(wav, i);
                    int v = (int)Math.Round(s * gain);
                    if (v > short.MaxValue) v = short.MaxValue;
                    else if (v < short.MinValue) v = short.MinValue;
                    wav[i] = (byte)(v & 0xFF);
                    wav[i + 1] = (byte)((v >> 8) & 0xFF);
                }
            }
            else
            {
                for (int i = dataOffset; i < end; i++)
                {
                    int centered = wav[i] - 128;
                    int v = 128 + (int)Math.Round(centered * gain);
                    if (v > 255) v = 255;
                    else if (v < 0) v = 0;
                    wav[i] = (byte)v;
                }
            }
            return true;
        }
    }
}
