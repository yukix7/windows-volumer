using NAudio.CoreAudioApi;

namespace TrayVolumeApp
{
    internal static class Program
    {
        private static NotifyIcon trayIcon = null!; // nullエラー回避
        private static System.Windows.Forms.Timer timer = null!; // nullエラー回避

        // Windows FormsやWPFのUIスレッドでは必須(STAThread)
        [STAThread]
        private static void Main()
        {
            // Windowsのテーマやスタイルを有効にする(これがないとクラシックな見た目になるらしい)
            Application.EnableVisualStyles();

            // Windowsフォームでのラベルやボタンの描画を新しい描画方法で行う(互換性をオフにしている)
            Application.SetCompatibleTextRenderingDefault(false);

            // トレイアイコン初期化
            trayIcon = new NotifyIcon
            {
                Visible = true,
                Text = "音量読み込み中...",
                ContextMenuStrip = new ContextMenuStrip()
            };
            trayIcon.ContextMenuStrip.Items.Add("終了", null, (s, e) => ExitApp());

            // タイマー設定（2秒ごとに更新）
            timer = new System.Windows.Forms.Timer { Interval = 2000 };
            timer.Tick += (s, e) => UpdateIcon();
            timer.Start();

            // 最初の更新
            UpdateIcon();

            // フォームなしで常駐
            Application.Run();
        }

        /// <summary>
        /// システムトレイアイコンの描画更新
        /// </summary>
        private static void UpdateIcon()
        {
            var (volume, deviceName) = GetNowDeviceInfo();
            int intVol = (int)Math.Round(volume);
            trayIcon.Text = $"音量：{intVol}%\n{deviceName}";

            using var bmp = new Bitmap(16, 16);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);

            using var font = new Font("Segoe UI", 8, FontStyle.Bold);
            var sz = g.MeasureString(intVol.ToString(), font);
            g.DrawString(intVol.ToString(), font, Brushes.Black, (16 - sz.Width) / 2, (16 - sz.Height) / 2);

            var hIcon = bmp.GetHicon();
            trayIcon.Icon?.Dispose();
            trayIcon.Icon = Icon.FromHandle(hIcon); // ここでトレイアイコンが更新される
        }

        /// <summary>
        /// 現在のデバイス情報を取得
        /// </summary>
        /// <returns></returns>
        private static (float nowVolume, string deviceName) GetNowDeviceInfo()
        {
            using var enumerator = new MMDeviceEnumerator(); // デバイスの類は基本アンマネージリソースなのでusingする(スコープを抜けると自動dispose)
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            // 音量
            float nowVolume = device.AudioEndpointVolume.MasterVolumeLevelScalar * 100;

            // デバイス名
            string deviceName = device.FriendlyName;

            return (nowVolume, deviceName);
        }

        /// <summary>
        /// アプリ終了処理
        /// </summary>
        private static void ExitApp()
        {
            timer.Stop();
            trayIcon.Visible = false;
            trayIcon.Dispose(); // trayIconはアンマネージだけどstaticだとアプリ終了までスコープを抜けないので手動でdisposeが必要
            Application.Exit();
        }
    }
}