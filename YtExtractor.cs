// Y動画保存君 - yt-dlp GUI front-end (mp4 / mp3 / wav / m4a / flac / opus)
// Build: build.cmd (uses the C# compiler bundled with Windows .NET Framework 4.8; C# 5 syntax only)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// assembly attributes must come after all using directives
[assembly: AssemblyTitle("Y動画保存君_1.0.0.1")]
[assembly: AssemblyProduct("Y動画保存君_1.0.0.1")]
[assembly: AssemblyCompany("Lychee")]
[assembly: AssemblyCopyright("© 2026 Lychee")] // 「著作権」
[assembly: AssemblyVersion("1.0.0.1")]            // バージョン
[assembly: AssemblyFileVersion("1.0.0.1")]        // 「ファイル バージョン」

class MainForm : Form
{
    TextBox urlBox, dirBox, logBox;
    ComboBox fmtBox, qualityBox, bitrateBox;
    CheckBox playlistBox, numberBox;
    Button runBtn, cancelBtn, browseBtn, openBtn;
    ProgressBar bar;
    Label status;
    Process proc;
    static readonly Regex PctRe = new Regex(@"\[download\]\s+([\d.]+)%");

    // display name -> (isAudio, format)
    static readonly string[][] Formats = {
        new[] { "mp4 (動画)", "v", "mp4" },
        new[] { "mp3 (音声)", "a", "mp3" },
        new[] { "wav (音声・無圧縮)", "a", "wav" },
        new[] { "m4a (音声)", "a", "m4a" },
        new[] { "flac (音声・可逆)", "a", "flac" },
        new[] { "opus (音声)", "a", "opus" },
    };

    MainForm()
    {
        Text = "Y動画保存君";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Font = new Font("Yu Gothic UI", 9.5f);
        ClientSize = new Size(640, 440);
        MinimumSize = new Size(480, 360);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(10) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        // RowStyles are matched by index: rows 0-6 fit their content, row 7 (log) takes the rest.
        grid.RowCount = 8;
        for (int r = 0; r < 7; r++) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        urlBox = new TextBox { Dock = DockStyle.Fill };
        urlBox.HandleCreated += delegate {
            SendMessage(urlBox.Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, "ここに YouTube の URL を貼り付け");
        };
        AddRow(grid, 0, "URL", urlBox, null);

        fmtBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        foreach (var f in Formats) fmtBox.Items.Add(f[0]);
        fmtBox.SelectedIndex = 0;
        playlistBox = new CheckBox { Text = "プレイリスト全体", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
        var fmtRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        numberBox = new CheckBox { Text = "番号を付ける (00001_)", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
        fmtRow.Controls.Add(fmtBox);
        fmtRow.Controls.Add(playlistBox);
        fmtRow.Controls.Add(numberBox);
        AddRow(grid, 1, "形式", fmtRow, null);

        // video: max height (default 1080p) / audio: bitrate (default 192 kbps)
        qualityBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        qualityBox.Items.AddRange(new object[] { "最高", "2160p", "1440p", "1080p", "720p", "480p", "360p" });
        qualityBox.SelectedItem = "1080p";
        bitrateBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        bitrateBox.Items.AddRange(new object[] { "320 kbps", "256 kbps", "192 kbps", "128 kbps", "96 kbps" });
        bitrateBox.SelectedItem = "192 kbps";
        var qRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        qRow.Controls.Add(qualityBox);
        qRow.Controls.Add(new Label { Text = "音声ビットレート", AutoSize = true, Margin = new Padding(16, 6, 6, 0) });
        qRow.Controls.Add(bitrateBox);
        AddRow(grid, 2, "画質", qRow, null);
        fmtBox.SelectedIndexChanged += delegate { UpdateOptionState(); };

        dirBox = new TextBox { Dock = DockStyle.Fill,
            Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") };
        browseBtn = new Button { Text = "参照...", AutoSize = true };
        browseBtn.Click += delegate {
            using (var d = new FolderBrowserDialog { SelectedPath = dirBox.Text })
                if (d.ShowDialog(this) == DialogResult.OK) dirBox.Text = d.SelectedPath;
        };
        AddRow(grid, 3, "保存先", dirBox, browseBtn);

        runBtn = new Button { Text = "ダウンロード", AutoSize = true };
        cancelBtn = new Button { Text = "中止", AutoSize = true, Enabled = false };
        openBtn = new Button { Text = "フォルダを開く", AutoSize = true };
        runBtn.Click += delegate { Start(); };
        cancelBtn.Click += delegate { Cancel(); };
        openBtn.Click += delegate { if (Directory.Exists(dirBox.Text)) Process.Start("explorer.exe", "\"" + dirBox.Text + "\""); };
        var btnRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        btnRow.Controls.AddRange(new Control[] { runBtn, cancelBtn, openBtn });
        grid.Controls.Add(btnRow, 1, 4);
        grid.SetColumnSpan(btnRow, 2);

        bar = new ProgressBar { Dock = DockStyle.Fill, Height = 18 };
        grid.Controls.Add(bar, 0, 5);
        grid.SetColumnSpan(bar, 3);
        status = new Label { AutoSize = true, Text = "待機中" };
        grid.Controls.Add(status, 0, 6);
        grid.SetColumnSpan(status, 3);

        logBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
            ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f), BackColor = SystemColors.Window };
        grid.Controls.Add(logBox, 0, 7);
        grid.SetColumnSpan(logBox, 3);

        Controls.Add(grid);
        AcceptButton = runBtn;
        FormClosing += delegate { Cancel(); };
        Shown += delegate { urlBox.Focus(); EnsureTools(); };
        UpdateOptionState();
    }

    // Quality applies to video only; bitrate to lossy audio only (wav/flac are lossless).
    void UpdateOptionState()
    {
        var f = Formats[fmtBox.SelectedIndex];
        var editable = fmtBox.Enabled;
        qualityBox.Enabled = editable && f[1] == "v";
        bitrateBox.Enabled = editable && f[1] == "a" && f[2] != "wav" && f[2] != "flac";
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    bool installing; // during tool install, inputs stay usable; only the download button is locked

    static void AddRow(TableLayoutPanel g, int row, string label, Control main, Control extra)
    {
        g.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 8, 0) }, 0, row);
        g.Controls.Add(main, 1, row);
        if (extra != null) g.Controls.Add(extra, 2, row); else g.SetColumnSpan(main, 2);
    }

    // Look next to the exe first, then the winget links folder, then PATH.
    // User/Machine PATH are re-read from the registry so tools installed after launch are found.
    static string FindTool(string name)
    {
        var dirs = new List<string>();
        dirs.Add(AppDomain.CurrentDomain.BaseDirectory);
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Links"));
        foreach (var t in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
            dirs.AddRange(Environment.ExpandEnvironmentVariables(Environment.GetEnvironmentVariable("PATH", t) ?? "").Split(';'));
        foreach (var dir in dirs)
        {
            try { var p = Path.Combine(dir.Trim(), name); if (File.Exists(p)) return p; } catch { }
        }
        return null;
    }

    // On startup: install yt-dlp / ffmpeg with winget only if missing.
    void EnsureTools()
    {
        var ids = new List<string>();
        if (FindTool("yt-dlp.exe") == null) ids.Add("yt-dlp.yt-dlp");
        if (FindTool("ffmpeg.exe") == null) ids.Add("Gyan.FFmpeg");
        if (FindTool("deno.exe") == null) ids.Add("DenoLand.Deno"); // JS runtime yt-dlp needs for YouTube
        if (ids.Count == 0) return;
        var winget = FindTool("winget.exe");
        if (winget == null)
        {
            Log("winget が見つかりません。yt-dlp.exe と ffmpeg.exe をこの exe と同じフォルダに置いてください。");
            return;
        }
        Log("必要なツールをインストールします: " + string.Join(", ", ids));
        InstallNext(winget, ids, 0);
    }

    void InstallNext(string winget, List<string> ids, int i)
    {
        installing = i < ids.Count;
        if (i >= ids.Count)
        {
            var ok = FindTool("yt-dlp.exe") != null && FindTool("ffmpeg.exe") != null;
            status.Text = ok ? "準備完了" : "インストールに失敗しました（ログを確認してください）";
            Log(status.Text);
            return;
        }
        status.Text = "インストール中: " + ids[i];
        RunTool(winget, "install -e --id " + ids[i] + " --source winget --accept-package-agreements --accept-source-agreements --disable-interactivity",
            code => InstallNext(winget, ids, i + 1));
    }

    static string Q(string s) { return "\"" + s.Replace("\"", "") + "\""; }

    void Start()
    {
        var url = urlBox.Text.Trim();
        if (url.Length == 0) { MessageBox.Show(this, "URL を入力してください。"); return; }
        var ytdlp = FindTool("yt-dlp.exe");
        if (ytdlp == null) { MessageBox.Show(this, "yt-dlp.exe が見つかりません。\nこの exe と同じフォルダに置くか、PATH に追加してください。"); return; }
        var ffmpeg = FindTool("ffmpeg.exe");
        if (ffmpeg == null) { MessageBox.Show(this, "ffmpeg.exe が見つかりません。\n音声変換と mp4 結合に必要です。"); return; }
        try { Directory.CreateDirectory(dirBox.Text); }
        catch (Exception ex) { MessageBox.Show(this, "保存先を作れません: " + ex.Message); return; }

        var f = Formats[fmtBox.SelectedIndex];
        var a = new StringBuilder("--newline --encoding utf-8 --no-mtime");
        a.Append(" --ffmpeg-location ").Append(Q(Path.GetDirectoryName(ffmpeg)));
        a.Append(" -P ").Append(Q(dirBox.Text));
        // numbering: playlist position, or a running counter for single videos -> 00001_title.ext
        a.Append(" -o ").Append(Q(numberBox.Checked ? "%(playlist_index,autonumber)05d_%(title)s.%(ext)s" : "%(title)s.%(ext)s"));
        if (!playlistBox.Checked) a.Append(" --no-playlist");
        if (f[1] == "v")
        {
            // sort: resolution up to the chosen height first, then prefer h264/aac for compatibility
            var q = (string)qualityBox.SelectedItem;
            var res = q == "最高" ? "res" : "res:" + q.TrimEnd('p');
            a.Append(" -f \"bv*+ba/b\" -S \"").Append(res).Append(",vcodec:h264,acodec:aac\" --merge-output-format mp4");
        }
        else
        {
            var lossless = f[2] == "wav" || f[2] == "flac";
            var kbps = ((string)bitrateBox.SelectedItem).Split(' ')[0];
            a.Append(" -x --audio-format ").Append(f[2]).Append(" --audio-quality ").Append(lossless ? "0" : kbps + "K");
        }
        a.Append(" -- ").Append(Q(url));

        logBox.Clear();
        bar.Value = 0;
        RunTool(ytdlp, a.ToString(), code => {
            if (code == 0) { bar.Value = 100; status.Text = "完了"; }
            else status.Text = "失敗 / 中止 (終了コード " + code + ")";
        });
    }

    // Run a console tool, stream its output to the log, call done(exitCode) on the UI thread.
    void RunTool(string exe, string args, Action<int> done)
    {
        var psi = new ProcessStartInfo(exe, args)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        // fresh PATH, so yt-dlp sees deno / ffmpeg installed after this app started
        psi.EnvironmentVariables["PATH"] = Environment.ExpandEnvironmentVariables(
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine) + ";" +
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) + ";" +
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Links"));

        Log("> " + Path.GetFileNameWithoutExtension(exe) + " " + args);
        SetBusy(true);
        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        proc = p;
        p.OutputDataReceived += (s, e) => OnLine(e.Data);
        p.ErrorDataReceived += (s, e) => OnLine(e.Data);
        p.Exited += delegate {
            var code = p.ExitCode;
            BeginInvoke((Action)delegate {
                SetBusy(false);
                p.Dispose(); proc = null;
                done(code);
            });
        };
        try { p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); }
        catch (Exception ex) { SetBusy(false); proc = null; Log("起動失敗: " + ex.Message); done(-1); }
    }

    void OnLine(string line)
    {
        if (line == null || IsDisposed) return;
        BeginInvoke((Action)delegate {
            var m = PctRe.Match(line);
            double pct;
            if (m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out pct))
            {
                bar.Value = Math.Max(0, Math.Min(100, (int)pct));
                status.Text = line.Replace("[download]", "").Trim();
                return; // progress lines are not logged, to keep the log short
            }
            var t = line.Trim();
            // skip winget spinner / progress-bar lines
            if (t.Length <= 1 || t.IndexOf('█') >= 0 || t.IndexOf('▒') >= 0) return;
            if (line.StartsWith("[ExtractAudio]") || line.StartsWith("[Merger]")) status.Text = "変換中...";
            Log(line);
        });
    }

    void Log(string s) { logBox.AppendText(s + Environment.NewLine); }

    void SetBusy(bool busy)
    {
        runBtn.Enabled = !busy; cancelBtn.Enabled = busy;
        urlBox.Enabled = fmtBox.Enabled = dirBox.Enabled = browseBtn.Enabled = playlistBox.Enabled = numberBox.Enabled = !busy || installing;
        UpdateOptionState();
        if (busy) status.Text = "開始...";
    }

    void Cancel()
    {
        var p = proc;
        if (p == null) return;
        try {
            // kill the whole tree, so a running ffmpeg child stops too
            Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { CreateNoWindow = true, UseShellExecute = false });
        } catch { }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
