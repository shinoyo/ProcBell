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

        public static AudioPlayback PlayPreset(string key, int volumePercent, Action onEnded = null)
        {
            SoundPlayer player = Chimes.Create(key, volumePercent);
            try
            {
                player.Play();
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
        }
    }

    internal static class Chimes
    {
        public const string Default = "Default";
        public const int PresetSeconds = 3;
        public static readonly string[] Keys = { Default };
        public static readonly string[] Names = { "デフォルト" };

        // MIDI notes, seconds between strikes, decay, overtone ratio and strength.
        private static readonly int[] Notes = { 65, 69, 72, 69, 77 };
        private const double Step = .19;
        private const double Decay = 9.0;
        private const double Ratio = 4.02;
        private const double Mix = .43;

        public static double GainFromPercent(int volumePercent)
        {
            int clamped = Math.Max(0, Math.Min(100, volumePercent));
            if (clamped == 0) return 0.0;
            if (clamped == 100) return 1.0;
            return Math.Pow(clamped / 100.0, 1.4);
        }

        public static SoundPlayer Create(string key, int volumePercent = 100)
        {
            double gain = GainFromPercent(volumePercent);
            const int rate = 24000;
            double[] samples = new double[rate * PresetSeconds];
            if (gain > 0.0)
            {
                for (int n = 0; n < Notes.Length; n++)
                {
                    double pitch = 440 * Math.Pow(2, (Notes[n] - 69) / 12.0);
                    int start = (int)(n * Step * rate);
                    for (int i = start; i < samples.Length; i++)
                    {
                        double t = (i - start) / (double)rate;
                        double envelope = Math.Min(1, t / .008) * Math.Exp(-Decay * t);
                        double phase = 2 * Math.PI * pitch * t;
                        samples[i] += envelope * (Math.Sin(phase)
                            + Mix * Math.Exp(-5 * t) * Math.Sin(phase * Ratio));
                    }
                }
            }

            MemoryStream stream = new MemoryStream();
            using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, true))
            {
                writer.Write(0x46464952); // RIFF
                writer.Write(36 + samples.Length * 2);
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
                writer.Write(samples.Length * 2);
                for (int i = 0; i < samples.Length; i++)
                {
                    double fade = Math.Min(1, (samples.Length - 1 - i) / (.2 * rate));
                    writer.Write((short)(22000 * gain * fade * Math.Tanh(samples[i])));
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
            byte[] scaled = TryScalePcmWav(raw, GainFromPercent(clamped));
            if (scaled != null)
            {
                return new SoundPlayer(new MemoryStream(scaled));
            }
            return new SoundPlayer(filePath);
        }

        private static byte[] TryScalePcmWav(byte[] wav, double gain)
        {
            if (wav == null || wav.Length < 44) return null;
            if (BitConverter.ToInt32(wav, 0) != 0x46464952 || BitConverter.ToInt32(wav, 8) != 0x45564157)
                return null;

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
                if (size < 0 || pos + size > wav.Length) break;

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
                return null;

            byte[] copy = (byte[])wav.Clone();
            int end = dataOffset + dataSize;
            if (bitsPerSample == 16)
            {
                for (int i = dataOffset; i + 1 < end; i += 2)
                {
                    short s = BitConverter.ToInt16(copy, i);
                    int v = (int)Math.Round(s * gain);
                    if (v > short.MaxValue) v = short.MaxValue;
                    else if (v < short.MinValue) v = short.MinValue;
                    copy[i] = (byte)(v & 0xFF);
                    copy[i + 1] = (byte)((v >> 8) & 0xFF);
                }
            }
            else
            {
                for (int i = dataOffset; i < end; i++)
                {
                    int centered = copy[i] - 128;
                    int v = 128 + (int)Math.Round(centered * gain);
                    if (v > 255) v = 255;
                    else if (v < 0) v = 0;
                    copy[i] = (byte)v;
                }
            }
            return copy;
        }
    }
}
