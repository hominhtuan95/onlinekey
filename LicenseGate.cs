using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace MusicApp;

internal static class LicenseGate
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MusicOnlineLicense");
    private static readonly string KeyFile = Path.Combine(Folder, "license.txt");
    private static long validUntil;

    public static bool Valid() => Stopwatch.GetTimestamp() < Volatile.Read(ref validUntil);

    public static bool Activate()
    {
        Uri endpoint;
        string machine;
        string savedKey;
        try
        {
            var config = Path.Combine(AppContext.BaseDirectory, "license-server.txt");
            var address = new Uri(File.ReadAllText(config).Trim(), UriKind.Absolute);
            if (address.Scheme != Uri.UriSchemeHttps &&
                !(address.Scheme == Uri.UriSchemeHttp && address.IsLoopback))
                throw new InvalidOperationException("Máy chủ kích hoạt phải dùng HTTPS.");
            endpoint = new Uri(address, "/api/check");

            using var registry = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            var machineGuid = registry?.GetValue("MachineGuid")?.ToString()
                ?? throw new InvalidOperationException("Không đọc được mã máy.");
            machine = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(machineGuid)));
            savedKey = File.Exists(KeyFile) ? File.ReadAllText(KeyFile).Trim() : "";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Kích hoạt Music");
            return false;
        }

        using var form = new Form
        {
            Text = "Kích hoạt Music online", Width = 460, Height = 200,
            StartPosition = FormStartPosition.CenterScreen
        };
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(12)
        };
        var input = new TextBox { Width = 400, MaxLength = 100, Text = savedKey, UseSystemPasswordChar = true };
        var button = new Button { Text = "Kích hoạt", AutoSize = true };
        var status = new Label { AutoSize = true, MaximumSize = new System.Drawing.Size(400, 0) };
        form.Controls.Add(panel);
        panel.Controls.Add(new Label { Text = "Nhập key do quản trị viên cấp", AutoSize = true });
        panel.Controls.Add(input);
        panel.Controls.Add(button);
        panel.Controls.Add(status);
        form.AcceptButton = button;

        async Task Verify()
        {
            var key = input.Text.Trim();
            if (key.Length == 0)
            {
                status.Text = "Vui lòng nhập key.";
                return;
            }

            button.Enabled = false;
            input.Enabled = false;
            status.Text = "Đang kiểm tra key…";
            var result = await Check(endpoint, key, machine);
            if (form.IsDisposed) return;
            if (result.Error != null)
            {
                status.Text = result.Error;
                input.Enabled = true;
                button.Enabled = true;
                return;
            }

            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(KeyFile, key);
            }
            catch (Exception ex)
            {
                status.Text = "Không lưu được key. " + ex.Message;
                input.Enabled = true;
                button.Enabled = true;
                return;
            }

            _ = Task.Run(() => Refresh(endpoint, key, machine));
            form.DialogResult = DialogResult.OK;
        }

        button.Click += async (_, _) => await Verify();
        form.Shown += async (_, _) =>
        {
            if (savedKey.Length > 0) await Verify();
        };
        return form.ShowDialog() == DialogResult.OK;
    }

    private static async Task Refresh(Uri endpoint, string key, string machine)
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(45));
            var result = await Check(endpoint, key, machine);
            if (result.Denied)
            {
                Volatile.Write(ref validUntil, 0);
                return;
            }
        }
    }

    private static async Task<(bool Denied, string? Error)> Check(Uri endpoint, string key, string machine)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var response = await Client.PostAsJsonAsync(endpoint, new { key, machine });
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                var denied = await response.Content.ReadFromJsonAsync<Reply>();
                return (true, denied?.Error ?? "Key đã bị từ chối.");
            }

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<Reply>();
            if (result == null || result.Seconds is < 1 or > 120)
                return (false, "Máy chủ trả về thời hạn kích hoạt không hợp lệ.");

            var deadline = started + result.Seconds * Stopwatch.Frequency;
            if (Stopwatch.GetTimestamp() >= deadline)
                return (false, "Key đã hết hạn trong lúc kiểm tra.");

            Volatile.Write(ref validUntil, deadline);
            return (false, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
            or System.Text.Json.JsonException or NotSupportedException or IOException)
        {
            return (false, "Chưa xác minh được key. Kiểm tra mạng và địa chỉ máy chủ.");
        }
    }

    private sealed record Reply(int Seconds, string? Error);
}
