using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;

namespace OazizzVisuals;

public sealed class MainForm : Form
{
    private readonly string gameDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        ".oazizzvisuals");
    private readonly string modsDir;
    private readonly TextBox nickname = new();
    private readonly ComboBox version = new();
    private readonly Label status = new();
    private readonly ListBox modList = new();
    private readonly Button play = new();

    public MainForm()
    {
        modsDir = Path.Combine(gameDir, "mods");
        Directory.CreateDirectory(modsDir);

        Text = "Oazizz Visuals";
        MinimumSize = new Size(820, 560);
        Size = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 20, 17);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        AllowDrop = true;
        DragEnter += (_, e) => e.Effect =
            e.Data?.GetDataPresent(DataFormats.FileDrop) == true
                ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
                ImportMods(paths);
        };

        Controls.Add(new Label {
            Text = "OAZIZZ VISUALS", Font = new Font("Segoe UI Semibold", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(94, 230, 145), AutoSize = true, Location = new Point(28, 22)
        });
        Controls.Add(new Label {
            Text = "MINECRAFT JAVA LAUNCHER", ForeColor = Color.FromArgb(145, 165, 153),
            AutoSize = true, Location = new Point(31, 63)
        });

        var account = MakePanel(28, 112, 420, 145);
        account.Controls.Add(Heading("Аккаунт"));
        nickname.Location = new Point(20, 55);
        nickname.Size = new Size(370, 32);
        nickname.PlaceholderText = "Никнейм";
        nickname.BackColor = Color.FromArgb(24, 36, 30);
        nickname.ForeColor = Color.White;
        nickname.BorderStyle = BorderStyle.FixedSingle;
        account.Controls.Add(nickname);
        account.Controls.Add(new Label {
            Text = "Локальный профиль: не подходит для серверов с проверкой лицензии.",
            ForeColor = Color.Silver, AutoSize = true, Location = new Point(20, 98),
            Font = new Font("Segoe UI", 8)
        });
        Controls.Add(account);

        var game = MakePanel(470, 112, 450, 145);
        game.Controls.Add(Heading("Версия Minecraft"));
        version.Location = new Point(20, 58);
        version.Size = new Size(390, 32);
        version.DropDownStyle = ComboBoxStyle.DropDownList;
        version.Items.AddRange(new object[] { "1.21.11", "1.21.10", "1.21.4", "1.20.1" });
        version.SelectedIndex = 0;
        version.BackColor = Color.FromArgb(24, 36, 30);
        version.ForeColor = Color.White;
        game.Controls.Add(version);
        Controls.Add(game);

        var panel = MakePanel(28, 280, 892, 250);
        panel.Controls.Add(Heading("Моды"));
        panel.Controls.Add(new Label {
            Text = "Перетащи .jar-файлы в окно или добавь их кнопкой.",
            ForeColor = Color.Silver, AutoSize = true, Location = new Point(20, 48)
        });
        modList.Location = new Point(20, 78);
        modList.Size = new Size(640, 145);
        modList.BackColor = Color.FromArgb(18, 28, 23);
        modList.ForeColor = Color.White;
        modList.BorderStyle = BorderStyle.FixedSingle;
        panel.Controls.Add(modList);

        var add = new Button { Text = "Добавить .jar", Location = new Point(690, 80), Size = new Size(170, 42) };
        StyleButton(add);
        add.Click += (_, _) => ChooseMods();
        panel.Controls.Add(add);

        var open = new Button { Text = "Открыть папку mods", Location = new Point(690, 135), Size = new Size(170, 42) };
        StyleButton(open);
        open.Click += (_, _) => Process.Start(new ProcessStartInfo("explorer.exe", modsDir) { UseShellExecute = true });
        panel.Controls.Add(open);
        Controls.Add(panel);

        play.Text = "PLAY";
        play.Location = new Point(28, 550);
        play.Size = new Size(210, 52);
        play.Font = new Font("Segoe UI Semibold", 13, FontStyle.Bold);
        play.BackColor = Color.FromArgb(55, 190, 105);
        play.ForeColor = Color.FromArgb(8, 20, 12);
        play.FlatStyle = FlatStyle.Flat;
        play.FlatAppearance.BorderSize = 0;
        play.Click += async (_, _) => await LaunchGame();
        Controls.Add(play);

        status.Text = "Игра хранится отдельно: " + gameDir;
        status.Location = new Point(260, 566);
        status.AutoSize = true;
        status.ForeColor = Color.FromArgb(145, 165, 153);
        Controls.Add(status);
        RefreshMods();
    }

    private static Panel MakePanel(int x, int y, int w, int h) =>
        new() { Location = new Point(x, y), Size = new Size(w, h), BackColor = Color.FromArgb(20, 31, 25) };

    private static Label Heading(string text) =>
        new() { Text = text, Font = new Font("Segoe UI Semibold", 13, FontStyle.Bold),
            ForeColor = Color.White, AutoSize = true, Location = new Point(20, 15) };

    private static void StyleButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(55, 190, 105);
        b.BackColor = Color.FromArgb(26, 46, 34);
        b.ForeColor = Color.FromArgb(115, 235, 157);
    }

    private void ChooseMods()
    {
        using var dialog = new OpenFileDialog {
            Filter = "Minecraft mods (*.jar)|*.jar", Multiselect = true
        };
        if (dialog.ShowDialog() == DialogResult.OK) ImportMods(dialog.FileNames);
    }

    private void ImportMods(string[] paths)
    {
        foreach (var file in paths.Where(p => p.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)))
            File.Copy(file, Path.Combine(modsDir, Path.GetFileName(file)), true);
        RefreshMods();
        status.Text = "Моды добавлены.";
    }

    private void RefreshMods()
    {
        modList.Items.Clear();
        foreach (var file in Directory.GetFiles(modsDir, "*.jar"))
            modList.Items.Add(Path.GetFileName(file));
    }

    private async Task LaunchGame()
    {
        string name = nickname.Text.Trim();
        if (name.Length is < 3 or > 16 || !name.All(c =>
            (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')))
        {
            MessageBox.Show("Ник должен содержать 3–16 латинских букв или цифр.");
            return;
        }

        play.Enabled = false;
        try
        {
            status.Text = "Проверка и загрузка файлов Minecraft...";
            var path = new MinecraftPath(gameDir);
            var launcher = new MinecraftLauncher(path);
            launcher.FileProgressChanged += (_, e) => status.Text = "Загрузка: " + e.Name;
            await launcher.InstallAsync(version.SelectedItem!.ToString()!);

            status.Text = "Запуск Minecraft...";
            var options = new MLaunchOption {
                Session = MSession.CreateOfflineSession(name),
                MaximumRamMb = 4096,
                GameLauncherName = "Oazizz Visuals",
                GameLauncherVersion = "1.0"
            };
            var process = await launcher.BuildProcessAsync(version.SelectedItem!.ToString()!, options);
            process.Start();
            status.Text = "Minecraft запущен.";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось запустить игру:\n" + ex.Message, "Oazizz Visuals");
            status.Text = "Ошибка запуска.";
        }
        finally { play.Enabled = true; }
    }
}
