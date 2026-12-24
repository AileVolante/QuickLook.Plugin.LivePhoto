using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using QuickLook.Common.Plugin;

namespace QuickLook.Plugin.LivePhoto
{
    public sealed class Plugin : IViewer
    {
        public int Priority { get { return 10; } }
        private Preview preview;
        public void Init() {}
        public bool CanHandle(string path)
        {
            return string.Equals(Path.GetExtension(path), ".livp", StringComparison.OrdinalIgnoreCase)
                && File.Exists(path);
        }
        public void Prepare(string path, ContextObject context)
        {
            context.SetPreferredSizeFit(new Size(940, 720), 0.85);
        }
        public void View(string path, ContextObject context)
        {
            Cleanup();
            context.Title = Path.GetFileName(path);
            preview = new Preview();
            context.ViewerContent = preview;
            context.IsBusy = false;
            preview.Open(path);
        }
        public void Cleanup()
        {
            if (preview != null) preview.Dispose();
            preview = null;
        }
    }

    public sealed class Preview : Grid, IDisposable
    {
        readonly Image photo = new Image { Stretch = Stretch.Uniform };
        readonly MediaElement movie = new MediaElement {
            LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
            Stretch = Stretch.Uniform, IsMuted = true, Opacity = 0
        };
        readonly TextBlock status = new TextBlock { Text = "Loading…", Foreground = Brushes.White,
            Background = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(12) };
        readonly Button play = new Button { Content = "▶  LIVE", IsEnabled = false };
        readonly Button sound = new Button { Content = "Muted", IsEnabled = false };
        bool disposed, playing;
        string temp;

        public Preview()
        {
            Background = Brushes.Black;
            Children.Add(photo);
            Children.Add(movie);
            Children.Add(status);
            var bar = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(12) };
            foreach (var b in new[] { play, sound })
            {
                b.Padding = new Thickness(12, 5, 12, 5);
                b.Margin = new Thickness(2);
                b.Focusable = false;
                bar.Children.Add(b);
            }
            Children.Add(bar);
            play.Click += delegate { if (playing) Stop(); else Start(); };
            sound.Click += delegate {
                movie.IsMuted = !movie.IsMuted;
                sound.Content = movie.IsMuted ? "Muted" : "Sound on";
                if (!playing) Start();
            };
            var hold = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            bool held = false;
            hold.Tick += delegate { hold.Stop(); if (!disposed && IsMouseCaptured) { held = true; Start(); } };
            MouseLeftButtonDown += (s,e) => {
                if (!play.IsEnabled || bar.IsMouseOver) return;
                e.Handled = true;
                if (CaptureMouse()) hold.Start();
            };
            MouseLeftButtonUp += (s,e) => { if (IsMouseCaptured) ReleaseMouseCapture(); };
            LostMouseCapture += delegate { hold.Stop(); if (held && !disposed) Stop(); held = false; };
            movie.MediaOpened += delegate {
                if (disposed) return;
                var still = photo.Source as BitmapSource;
                if (still != null && movie.NaturalVideoWidth > 0 &&
                    (still.PixelHeight > still.PixelWidth) != (movie.NaturalVideoHeight > movie.NaturalVideoWidth))
                    movie.LayoutTransform = new RotateTransform(QuarterTurn(temp));
                if (playing) movie.Opacity = 1;
            };
            movie.MediaEnded += delegate { if (!disposed) Stop(); };
            movie.MediaFailed += delegate {
                if (disposed) return;
                playing = false;
                movie.Opacity = 0;
                play.IsEnabled = sound.IsEnabled = false;
                Notify("Video unavailable · Check Windows HEVC support");
            };
        }

        // Inspect only the bounded QuickTime atom headers, never the compressed frames.
        static int QuarterTurn(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                using (var reader = new BinaryReader(stream))
                {
                    long end = stream.Length;
                    for (int i = 0; i < 128 && stream.Position + 8 <= end; i++)
                    {
                        long start = stream.Position;
                        long size = (uint)System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32());
                        string type = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));
                        if (size == 1) size = System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt64());
                        if (size < stream.Position - start || size > end - start) break;
                        if (type == "moov" || type == "trak") { end = start + size; continue; }
                        if (type == "tkhd" && size >= 72)
                        {
                            int offset = reader.ReadByte() == 1 ? 55 : 43;
                            stream.Seek(offset, SeekOrigin.Current);
                            return System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32()) < 0 ? -90 : 90;
                        }
                        stream.Position = start + size;
                    }
                }
            }
            catch (IOException) {}
            return 90;
        }

        void Notify(string message)
        {
            status.Text = message;
            status.Visibility = message == "" ? Visibility.Collapsed : Visibility.Visible;
        }

        void Start()
        {
            if (!play.IsEnabled || disposed) return;
            playing = true;
            play.Content = "■  LIVE";
            movie.Position = TimeSpan.Zero;
            if (movie.NaturalVideoWidth > 0) movie.Opacity = 1;
            movie.Play();
        }

        void Stop()
        {
            playing = false;
            movie.Opacity = 0;
            movie.Stop();
            play.Content = "▶  LIVE";
        }

        public async void Open(string path)
        {
            var clip = Path.Combine(Path.GetTempPath(), "QLLive-" + Guid.NewGuid().ToString("N") + ".mov");
            try
            {
                var image = await Task.Run(() => Read(path, clip));
                if (disposed) { Delete(clip); return; }
                temp = clip;
                photo.Source = image;
                if (!File.Exists(clip)) { Notify("Still only · No video found"); return; }
                Notify(image == null ? "Still unavailable · Check Windows HEIF support" : "");
                play.IsEnabled = sound.IsEnabled = true;
                movie.Source = new Uri(clip);
                Start();
            }
            catch (Exception)
            {
                Delete(clip);
                if (!disposed) Notify("Cannot read this LIVP file");
            }
        }

        // Never use archive filenames as extraction paths.
        public static BitmapSource Read(string path, string clip)
        {
            BitmapSource result = null;
            using (var archive = ZipFile.OpenRead(path))
            {
                if (archive.Entries.Count > 128) throw new InvalidDataException();
                foreach (var item in archive.Entries)
                {
                    if (item.Name.StartsWith(".") || item.Length == 0) continue;
                    string ext = Path.GetExtension(item.Name).ToLowerInvariant();
                    if ((ext == ".mov" || ext == ".mp4") && !File.Exists(clip))
                    {
                        using (var output = new FileStream(clip, FileMode.CreateNew, FileAccess.Write))
                            Copy(item, output, 256 << 20);
                    }
                    if (result != null) continue;
                    if (ext != ".heic" && ext != ".heif" && ext != ".jpg" && ext != ".jpeg" && ext != ".png") continue;
                    using (var data = new MemoryStream())
                    {
                        Copy(item, data, 64 << 20);
                        data.Position = 0;
                        try
                        {
                            var image = new BitmapImage();
                            image.BeginInit();
                            image.CacheOption = BitmapCacheOption.OnLoad;
                            image.StreamSource = data;
                            image.DecodePixelWidth = 2560;
                            image.EndInit();
                            image.Freeze();
                            result = image;
                        }
                        catch (Exception) { /* Keep the video usable if the still codec is missing. */ }
                    }
                }
            }
            if (result == null && !File.Exists(clip)) throw new InvalidDataException();
            return result;
        }

        static void Copy(ZipArchiveEntry entry, Stream output, int limit)
        {
            if (entry.Length > limit) throw new InvalidDataException();
            using (var input = entry.Open())
            {
                var buffer = new byte[65536];
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (output.Length + count > limit) throw new InvalidDataException();
                    output.Write(buffer, 0, count);
                }
            }
        }

        static async void Delete(string name)
        {
            if (name == null) return;
            for (int i = 0; i < 6; i++)
            {
                try { File.Delete(name); return; }
                catch (IOException) {}
                catch (UnauthorizedAccessException) { return; }
                await Task.Delay(500);
            }
        }

        public void Dispose()
        {
            disposed = true;
            if (IsMouseCaptured) ReleaseMouseCapture();
            movie.Close();
            movie.Source = null;
            photo.Source = null;
            Delete(temp);
        }
    }
}
