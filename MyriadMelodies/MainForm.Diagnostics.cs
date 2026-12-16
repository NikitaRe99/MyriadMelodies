using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace MyriadMelodies
{
    public partial class MainForm
    {
        private string errorStatus;
        private bool restarting;
        private IntPtr displayGame;
        private long nextGameLookup;
        private IntPtr verifiedTarget;
        private long verifiedUntil;
        private int permissionDenied;

        private void SetError(string status)
        {
            errorStatus = status;
            UpdateCaptureState();
        }

        private void UpdateStatus(bool running, bool sampling)
        {
            string status;
            Color color = Color.FromArgb(153, 214, 198);
            if (sampling) status = "● Считывание";
            else if (screenCapture.IsRecovering) status = "● Восстановление";
            else if (running)
            {
                IntPtr foreground = WindowCaptureGeometry.GetForegroundWindow();
                bool active = CanSendInput(foreground);
                status = active ? "● В работе" : "● Игра неактивна";
                color = active ? Color.FromArgb(181, 244, 191) : Color.LightGray;
                if (SelectedGameWindow == null)
                {
                    if (active) displayGame = foreground;
                    else
                    {
                        if (Environment.TickCount64 >= nextGameLookup)
                        {
                            nextGameLookup = Environment.TickCount64 + 1500;
                            displayGame = IntPtr.Zero;
                            foreach (var candidate in WindowCaptureTarget.FindGameWindows())
                                if (Screen.FromHandle(candidate.Handle).DeviceName == captureMonitorDevice)
                                { displayGame = candidate.Handle; break; }
                        }
                        if (displayGame == IntPtr.Zero)
                        {
                            status = "● Ожидание игры";
                            color = Color.Khaki;
                        }
                        else if (WindowCaptureGeometry.IsIconic(displayGame)) status = "● Окно свёрнуто";
                    }
                }
            }
            else if (errorStatus != null)
            {
                status = errorStatus;
                color = status == "● Недостаточно прав" ? Color.SandyBrown : Color.LightSalmon;
            }
            else if (WaitingForGame || SelectedGameWindow is { IsAvailable: false })
            {
                status = "● Ожидание игры";
                color = Color.Khaki;
            }
            else if (SelectedGameWindow is WindowCaptureTarget game && WindowCaptureGeometry.IsIconic(game.Handle))
            {
                status = "● Окно свёрнуто";
                color = Color.LightGray;
            }
            else status = "● Готово";
            captureStatus.Text = UiText.T(status);
            captureStatus.ForeColor = color;
        }

        private void CheckSource()
        {
            if (!Enabled || monitorSelector.DroppedDown || customColorSamplingInProgress != 0) return;
            if (screenCapture.IsRunning || screenCapture.IsRecovering)
            {
                if (Volatile.Read(ref permissionDenied) != 0 || keyInput.Failure != null)
                {
                    screenCapture.Stop();
                    keyInput.ReleaseAll();
                    if (Volatile.Read(ref permissionDenied) != 0) OfferRestart();
                    else ShowInputFailure();
                    return;
                }
                ValidateWindowCapture();
                return;
            }
            if (WaitingForGame || SelectedGameWindow is { IsAvailable: false })
            {
                RefreshMonitors(polling: true);
            }
            else if (SelectedGameWindow != null)
            {
                monitorSelector.Invalidate();
                RecalculateCaptureRegions();
                UpdateCaptureState();
            }
        }

        private bool PrepareInput()
        {
            if (!keyInput.ResetFailure()) { ShowInputFailure(); return false; }
            Volatile.Write(ref permissionDenied, 0);
            verifiedTarget = IntPtr.Zero;
            nextGameLookup = 0;
            var game = SelectedGameWindow;
            if (monitorSelector.SelectedItem is MonitorOption)
            {
                Rectangle display = SelectedMonitorBounds;
                foreach (var candidate in WindowCaptureTarget.FindGameWindows())
                {
                    if (Screen.FromHandle(candidate.Handle).Bounds != display) continue;
                    game = candidate;
                    if (WindowCaptureGeometry.IsIconic(game.Handle)) break;
                    Rectangle client = WindowCaptureGeometry.Read(game.Handle).ClientBounds;
                    if (client != display)
                    {
                        using var prompt = new CapturePrompt(UiText.T("Проверка источника"),
                            UiText.T("Игра занимает только часть экрана. Зоны могут не совпасть с нотами. Переключиться на захват окна?"),
                            UiText.T("Выбрать окно"), UiText.T("Оставить экран"));
                        if (prompt.ShowDialog(this) == DialogResult.OK)
                        {
                            RefreshMonitors();
                            int index = -1;
                            for (int i = 0; i < monitorSelector.Items.Count; i++)
                                if (monitorSelector.Items[i] is WindowCaptureTarget target && target.Handle == game.Handle)
                                    index = i;
                            if (index < 0) throw new CaptureSourceUnavailableException(UiText.T("Окно игры закрыто."));
                            monitorSelector.SelectedIndex = index;
                        }
                    }
                    break;
                }
            }
            if (game != null && game.IsAvailable && !WindowCaptureGeometry.IsIconic(game.Handle)
                && InputIntegrity.IsHigher(game.ProcessId))
            {
                OfferRestart();
                return false;
            }
            return true;
        }

        // Display capture can acquire a different game after Start. Check on focus
        // change and periodically, without querying the process token every frame.
        private bool InputAllowed(IntPtr target)
        {
            if (Volatile.Read(ref permissionDenied) != 0) return false;

            long now = Environment.TickCount64;
            if (target != verifiedTarget || now >= verifiedUntil)
            {
                if (InputIntegrity.IsHigher(WindowCaptureTarget.GetProcessId(target)))
                {
                    Volatile.Write(ref permissionDenied, 1);
                    keyInput.ReleaseAll();
                    return false;
                }
                verifiedTarget = target;
                verifiedUntil = now + 5000;
            }
            return keyInput.Failure == null && WindowCaptureGeometry.GetForegroundWindow() == target;
        }

        private void ShowInputFailure()
        {
            SetError("● Ошибка ввода");
            var error = keyInput.Failure;
            using var dialog = new OverlayMessageDialog(UiText.T("Ошибка отправки клавиш"),
                UiText.T("Windows не приняла событие клавиатуры. Захват остановлен. Проверьте активное окно и права запуска игры и программы."),
                error == null ? null : $"{error.Message}, Win32: {error.NativeErrorCode}");
            dialog.ShowDialog(this);
        }

        private void OfferRestart()
        {
            SetError("● Недостаточно прав");
            using var prompt = new CapturePrompt(UiText.T("Недостаточно прав"),
                UiText.T("У игры больше прав, чем у программы. Windows может блокировать нажатия. Перезапустить MyriadMelodies от имени администратора?"),
                UiText.T("Запустить от администратора"), UiText.T("Отмена"));
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                settingsStore.Save(CapturePreferences());
                var start = new ProcessStartInfo(Environment.ProcessPath ?? Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" };
                using var process = Process.Start(start);
                if (process == null) throw new InvalidOperationException(UiText.T("Не удалось перезапустить программу"));
                restarting = true;
                Close();
            }
            catch (Win32Exception error) when (error.NativeErrorCode == 1223) { }
            catch (Exception error)
            {
                OverlayMessageDialog.ShowError(this, UiText.T("Не удалось перезапустить программу"), error);
            }
        }

        private List<string> MismatchedZones(Color[] colors, ColorPaletteStyle style)
        {
            var mismatch = new List<string>();
            for (int i = 0; i < colors.Length; i++)
            {
                Color sample = colors[i];
                Color neutral = ColorPaletteCatalog.NeutralColor;
                bool matches = i switch
                {
                    1 => DetectColorSignal(sample, style) == ColorSignal.LongPress,
                    4 => DetectColorSignal(sample, style) == ColorSignal.ShortPress,
                    _ => Math.Abs(sample.R - neutral.R) < colorTolerance &&
                         Math.Abs(sample.G - neutral.G) < colorTolerance &&
                         Math.Abs(sample.B - neutral.B) < colorTolerance
                };
                if (!matches)
                    mismatch.Add(LaneBindings.DisplayName(AreaKeys[i]));
            }
            return mismatch;
        }

        private async void CheckColors_Click(object sender, EventArgs e)
        {
            if (screenCapture.IsRunning || screenCapture.IsRecovering ||
                comboStyle.SelectedItem is not ColorPaletteStyle style ||
                Interlocked.Exchange(ref customColorSamplingInProgress, 1) != 0) return;
            lock (inputProcessingSync) { suppressKeyInput = 1; keyInput.ReleaseAll(); }
            UpdateCaptureState();
            try
            {
                using var prompt = new CapturePrompt(UiText.T("Проверить цвета"),
                    UiText.T("Откройте в игре «Стили интерфейса». Выберите тот же режим и тему, что и в программе. Проверка не меняет настройки."),
                    UiText.T("Проверить"), UiText.T("Отмена"));
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                var colors = await SampleZonesAsync(lifetimeCancellation.Token);
                errorStatus = null;
                var mismatch = MismatchedZones(colors, style);
                string result = mismatch.Count == 0 ? UiText.T("Цвета всех шести зон совпадают с темой.") :
                    UiText.F("Цвета зон {0} отличаются. Проверьте источник захвата, режим, тему и допуск цвета.",
                        "Colors differ in zones {0}. Check the capture source, mode, theme and color tolerance.", string.Join(", ", mismatch));
                using var report = new OverlayMessageDialog(UiText.T("Проверить цвета"), result);
                report.ShowDialog(this);
            }
            catch (Exception) when (lifetimeCancellation.IsCancellationRequested) { }
            catch (Exception error)
            {
                if (error is not CaptureSourceUnavailableException) SetError("● Ошибка захвата");
                OverlayMessageDialog.ShowError(this, UiText.T("Не удалось считать цвета"), error);
            }
            finally
            {
                lock (inputProcessingSync) suppressKeyInput = 0;
                Interlocked.Exchange(ref customColorSamplingInProgress, 0);
                if (!IsDisposed && !Disposing) UpdateCaptureState();
            }
        }
    }
}
