using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace SimuladorConcurrencia2
{
    public partial class MainForm : Form
    {
        // Random para simular métricas si lo deseas con el botón Iniciar
        private readonly Random _rndDash = new Random();

        // >>>>>>>>>>>>>> Estado del Dashboard (últimos valores) <<<<<<<<<<<<<
        private double _dashLastThroughput = 0.0;
        private double _dashLastLatency = 0.0;     // ms/op
        private int _dashDeadlocks = 0;

        public MainForm()
        {
            InitializeComponent();

            // Construir por código las pestañas
            SetupDashboardTab();
            SetupRaceTab();
            SetupPhilosophersTab();
            SetupBankerTab();
        }

        // Evento del Tab (si no lo usas, puedes dejarlo vacío)
        private void tabPage1_Click(object sender, EventArgs e) { }

        // Botones inferiores del Designer (button1/button2)
        private void btnStart_Click_1(object sender, EventArgs e)
        {
            lblThreads.Text = "Hilos: 10";
            // Ejemplo: simulación rápida (puedes quitarlo si ya no lo usas)
            UpdateDashboardPartial(
                throughput: _rndDash.NextDouble() * 200,
                latencyMs: 5 + _rndDash.NextDouble() * 15,
                deadlocksDelta: null);
            LogEvent("Inicio", "Simulación iniciada");
        }

        private void btnStop_Click_1(object sender, EventArgs e)
        {
            lblThreads.Text = "Hilos: 0";
            // Ponemos todo en 0 y dejamos el contador de deadlocks como está
            UpdateDashboard(_dashLastThroughput = 0, _dashLastLatency = 0, _dashDeadlocks);
            LogEvent("Paro", "Simulación detenida");
        }

        // ===============================
        // === Dashboard =================
        // ===============================
        private Chart chartThroughput;
        private Chart chartDeadlocks;
        private Chart chartLatency;
        private Label kpiThroughput;
        private Label kpiLatency;
        private Label kpiDeadlocksTotal;
        private ListView lvEvents;

        private void SetupDashboardTab()
        {
            // Layout: 2 filas (gráficas arriba, KPIs + eventos abajo)
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(8)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
            tabDashboard.Controls.Add(root);

            // Gráficas
            chartThroughput = CreateChart("Throughput (ops/seg)", "Tiempo", "Ops/s");
            chartDeadlocks = CreateChart("Deadlocks por minuto", "Tiempo", "# Deadlocks");
            chartLatency = CreateChart("Latencia promedio (ms)", "Tiempo", "ms");
            root.Controls.Add(chartThroughput, 0, 0);
            root.Controls.Add(chartDeadlocks, 1, 0);
            root.Controls.Add(chartLatency, 2, 0);

            // Panel inferior: KPIs + eventos
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(4)
            };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            root.SetColumnSpan(bottom, 3);
            root.Controls.Add(bottom, 0, 1);

            // KPIs
            var kpiPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(8)
            };
            for (int i = 0; i < 6; i++) kpiPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var kpiTitle = new Label { Text = "KPIs", Font = new Font(Font, FontStyle.Bold), AutoSize = true };
            kpiThroughput = new Label { Text = "Throughput: — ops/s", AutoSize = true };
            kpiLatency = new Label { Text = "Latencia media: — ms", AutoSize = true };
            kpiDeadlocksTotal = new Label { Text = "Deadlocks totales: 0", AutoSize = true };
            kpiPanel.Controls.Add(kpiTitle, 0, 0);
            kpiPanel.Controls.Add(kpiThroughput, 0, 1);
            kpiPanel.Controls.Add(kpiLatency, 0, 2);
            kpiPanel.Controls.Add(kpiDeadlocksTotal, 0, 3);
            bottom.Controls.Add(kpiPanel, 0, 0);

            // Eventos recientes
            var rightPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(8)
            };
            rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rightPanel.Controls.Add(new Label { Text = "Eventos recientes", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);

            lvEvents = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true
            };
            lvEvents.Columns.Add("Hora", 120);
            lvEvents.Columns.Add("Tipo", 120);
            lvEvents.Columns.Add("Detalle", 350);
            rightPanel.Controls.Add(lvEvents, 0, 1);
            bottom.Controls.Add(rightPanel, 1, 0);
        }

        private Chart CreateChart(string title, string xTitle, string yTitle)
        {
            var ch = new Chart { Dock = DockStyle.Fill };
            var area = new ChartArea("area");
            area.AxisX.Title = xTitle;
            area.AxisY.Title = yTitle;
            ch.ChartAreas.Add(area);

            var series = new Series("s1")
            {
                ChartType = SeriesChartType.Line,
                XValueType = ChartValueType.Int32,
                YValueType = ChartValueType.Double
            };
            ch.Series.Add(series);
            ch.Titles.Add(title);
            return ch;
        }

        // Actualización directa con todos los valores
        private void UpdateDashboard(double throughputOpsSec, double avgLatencyMs, int deadlocksTotal)
        {
            kpiThroughput.Text = $"Throughput: {throughputOpsSec:F2} ops/s";
            kpiLatency.Text = $"Latencia media: {avgLatencyMs:F4} ms";
            kpiDeadlocksTotal.Text = $"Deadlocks totales: {deadlocksTotal}";

            void addPoint(Chart c, double y)
            {
                var s = c.Series[0];
                int x = s.Points.Count;
                s.Points.AddXY(x, y);
                if (s.Points.Count > 60) s.Points.RemoveAt(0);
                c.ResetAutoValues();
            }
            addPoint(chartThroughput, throughputOpsSec);
            addPoint(chartDeadlocks, deadlocksTotal);
            addPoint(chartLatency, avgLatencyMs);
        }

        // Helper: permite actualizar parcialmente el dashboard (solo lo que cambió)
        private void UpdateDashboardPartial(double? throughput = null, double? latencyMs = null, int? deadlocksDelta = null)
        {
            if (throughput.HasValue) _dashLastThroughput = throughput.Value;
            if (latencyMs.HasValue) _dashLastLatency = latencyMs.Value;
            if (deadlocksDelta.HasValue) _dashDeadlocks += deadlocksDelta.Value;

            UpdateDashboard(_dashLastThroughput, _dashLastLatency, _dashDeadlocks);
        }

        // Helper: actualizar dashboard desde un experimento de Race
        private void UpdateDashboardFromRace(long operations, double msElapsed)
        {
            if (msElapsed <= 0) msElapsed = 1;
            double thr = operations / (msElapsed / 1000.0);          // ops / s
            double lat = operations > 0 ? (msElapsed / operations) : 0.0; // ms / op
            UpdateDashboardPartial(thr, lat, null);
            LogEvent("Race", $"Ops={operations:N0}, t={msElapsed:F1} ms, thr={thr:F2} ops/s, lat={lat:F4} ms/op");
        }

        private void LogEvent(string tipo, string detalle)
        {
            var item = new ListViewItem(DateTime.Now.ToString("HH:mm:ss"));
            item.SubItems.Add(tipo);
            item.SubItems.Add(detalle);
            lvEvents.Items.Insert(0, item);
            if (lvEvents.Items.Count > 200) lvEvents.Items.RemoveAt(lvEvents.Items.Count - 1);
        }

        // ===============================
        // === Race Condition ============
        // ===============================
        private GroupBox grpParams;
        private NumericUpDown nudIterations;
        private NumericUpDown nudThreads;
        private ComboBox cboMode;
        private Button btnRunRace;
        private Button btnCancelRace;
        private Label lblExpected;
        private Label lblObserved;
        private Label lblError;
        private Label lblElapsed;
        private ListView lvRuns;
        private CancellationTokenSource? _raceCts;

        private void SetupRaceTab()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            tabRace.Controls.Add(layout);

            // Parámetros
            grpParams = new GroupBox { Text = "Parámetros", Dock = DockStyle.Fill };
            var pnlParams = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(10)
            };
            for (int i = 0; i < 2; i++) pnlParams.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 6; i++) pnlParams.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            pnlParams.Controls.Add(new Label { Text = "Iteraciones por hilo:", AutoSize = true }, 0, 0);
            nudIterations = new NumericUpDown { Minimum = 1, Maximum = 50_000_000, Value = 1_000_000, Increment = 10_000, Dock = DockStyle.Fill };
            pnlParams.Controls.Add(nudIterations, 1, 0);

            pnlParams.Controls.Add(new Label { Text = "Número de hilos:", AutoSize = true }, 0, 1);
            nudThreads = new NumericUpDown { Minimum = 1, Maximum = 128, Value = 8, Dock = DockStyle.Fill };
            pnlParams.Controls.Add(nudThreads, 1, 1);

            pnlParams.Controls.Add(new Label { Text = "Modo:", AutoSize = true }, 0, 2);
            cboMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cboMode.Items.AddRange(new object[] { "Sin sincronización", "Con lock" });
            cboMode.SelectedIndex = 0;
            pnlParams.Controls.Add(cboMode, 1, 2);

            btnRunRace = new Button { Text = "▶ Ejecutar", Dock = DockStyle.Fill };
            btnCancelRace = new Button { Text = "■ Cancelar", Dock = DockStyle.Fill, Enabled = false };
            pnlParams.Controls.Add(btnRunRace, 0, 4);
            pnlParams.Controls.Add(btnCancelRace, 1, 4);

            grpParams.Controls.Add(pnlParams);
            layout.Controls.Add(grpParams, 0, 0);

            // Resultados
            var grpResults = new GroupBox { Text = "Resultados", Dock = DockStyle.Fill };
            var pnlResults = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(10)
            };
            for (int i = 0; i < 2; i++) pnlResults.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 6; i++) pnlResults.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            lblExpected = new Label { Text = "Esperado: —", AutoSize = true };
            lblObserved = new Label { Text = "Observado: —", AutoSize = true };
            lblError = new Label { Text = "Error: — %", AutoSize = true };
            lblElapsed = new Label { Text = "Tiempo: — ms", AutoSize = true };

            pnlResults.Controls.Add(new Label { Text = "Valor esperado:", AutoSize = true }, 0, 0);
            pnlResults.Controls.Add(lblExpected, 1, 0);
            pnlResults.Controls.Add(new Label { Text = "Valor observado:", AutoSize = true }, 0, 1);
            pnlResults.Controls.Add(lblObserved, 1, 1);
            pnlResults.Controls.Add(new Label { Text = "Error (%):", AutoSize = true }, 0, 2);
            pnlResults.Controls.Add(lblError, 1, 2);
            pnlResults.Controls.Add(new Label { Text = "Tiempo (ms):", AutoSize = true }, 0, 3);
            pnlResults.Controls.Add(lblElapsed, 1, 3);

            pnlResults.Controls.Add(new Label { Text = "Historial:", AutoSize = true }, 0, 4);
            lvRuns = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
            lvRuns.Columns.Add("Modo", 140);
            lvRuns.Columns.Add("Hilos", 60, HorizontalAlignment.Right);
            lvRuns.Columns.Add("Iter/Hilo", 100, HorizontalAlignment.Right);
            lvRuns.Columns.Add("Esperado", 100, HorizontalAlignment.Right);
            lvRuns.Columns.Add("Observado", 100, HorizontalAlignment.Right);
            lvRuns.Columns.Add("Error %", 80, HorizontalAlignment.Right);
            lvRuns.Columns.Add("Tiempo ms", 90, HorizontalAlignment.Right);
            pnlResults.SetColumnSpan(lvRuns, 2);
            pnlResults.Controls.Add(lvRuns, 0, 5);

            grpResults.Controls.Add(pnlResults);
            layout.Controls.Add(grpResults, 1, 0);

            // Eventos
            btnRunRace.Click += async (s, e) => await RunRaceAsync();
            btnCancelRace.Click += (s, e) => _raceCts?.Cancel();
        }

        private enum RaceMode { NoSync, Lock }

        private sealed class RaceRunner
        {
            private readonly int _threads;
            private readonly int _iterationsPerThread;
            private readonly RaceMode _mode;

            private int _counter;
            private readonly object _mtx = new();
            private readonly Random _rnd = new();

            public RaceRunner(int threads, int iterationsPerThread, RaceMode mode)
            {
                _threads = threads;
                _iterationsPerThread = iterationsPerThread;
                _mode = mode;
            }

            public async Task<(long expected, long observed, double msElapsed)> RunAsync(CancellationToken ct)
            {
                _counter = 0;
                var sw = Stopwatch.StartNew();

                var tasks = new Task[_threads];
                for (int t = 0; t < _threads; t++)
                {
                    tasks[t] = Task.Run(() =>
                    {
                        for (int i = 0; i < _iterationsPerThread; i++)
                        {
                            ct.ThrowIfCancellationRequested();

                            if (_mode == RaceMode.NoSync)
                            {
                                int temp = _counter;
                                if ((i & 0x3FF) == 0) Thread.SpinWait(20 + _rnd.Next(50));
                                temp++;
                                _counter = temp;
                            }
                            else
                            {
                                lock (_mtx)
                                {
                                    int temp = _counter;
                                    temp++;
                                    _counter = temp;
                                }
                            }
                        }
                    }, ct);
                }

                try { await Task.WhenAll(tasks); }
                finally { sw.Stop(); }

                long expected = (long)_threads * _iterationsPerThread;
                long observed = _counter;
                return (expected, observed, sw.Elapsed.TotalMilliseconds);
            }
        }

        private async Task RunRaceAsync()
        {
            int iterations = (int)nudIterations.Value;
            int threads = (int)nudThreads.Value;
            var mode = cboMode.SelectedIndex == 0 ? RaceMode.NoSync : RaceMode.Lock;

            btnRunRace.Enabled = false;
            btnCancelRace.Enabled = true;
            _raceCts = new CancellationTokenSource();

            try
            {
                var runner = new RaceRunner(threads, iterations, mode);
                var (expected, observed, ms) = await runner.RunAsync(_raceCts.Token);

                double errorPct = expected == 0 ? 0 : Math.Abs((expected - observed) * 100.0 / expected);

                lblExpected.Text = $"Esperado: {expected:N0}";
                lblObserved.Text = $"Observado: {observed:N0}";
                lblError.Text = $"Error: {errorPct:F4} %";
                lblElapsed.Text = $"Tiempo: {ms:F1} ms";

                // >>>>>>>> CONEXIÓN DASHBOARD (Race) <<<<<<<<
                // Usamos operaciones observadas (más realistas) para throughput y latencia:
                UpdateDashboardFromRace(observed, ms);

                var item = new ListViewItem(mode == RaceMode.NoSync ? "Sin sincronización" : "Con lock");
                item.SubItems.Add(threads.ToString());
                item.SubItems.Add(iterations.ToString("N0"));
                item.SubItems.Add(expected.ToString("N0"));
                item.SubItems.Add(observed.ToString("N0"));
                item.SubItems.Add(errorPct.ToString("F4"));
                item.SubItems.Add(ms.ToString("F1"));
                lvRuns.Items.Add(item);
            }
            catch (OperationCanceledException)
            {
                lblExpected.Text = "Esperado: — (cancelado)";
                lblObserved.Text = "Observado: —";
                lblError.Text = "Error: — %";
                lblElapsed.Text = "Tiempo: — ms";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error en experimento",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnRunRace.Enabled = true;
                btnCancelRace.Enabled = false;
                _raceCts?.Dispose();
                _raceCts = null;
            }
        }

        // ===============================
        // === Filósofos =================
        // ===============================
        private Panel pnlTable;
        private NumericUpDown nudPhilos;
        private ComboBox cboPhiloPolicy;
        private TrackBar trkSpeed;
        private Button btnPhiloStart;
        private Button btnPhiloStop;
        private ListView lvPhiloEvents;
        private System.Windows.Forms.Timer uiTimerPhilo;
        private enum PhiloState { Thinking, Hungry, Eating, Blocked }

        private CancellationTokenSource? _philoCts;
        private Philosopher[]? _philos;
        private Chopstick[]? _sticks;
        private SemaphoreSlim? _butler; // mayordomo

        // Deadlock: contador, última config y temporizador de no-progreso
        private int _philoDeadlocks = 0;
        private Label lblPhiloDeadlocks;
        private Button btnPhiloRecover;
        private Stopwatch _philoNoProgressSw = new Stopwatch();
        private int _lastEatingCount = 0;
        private int _lastPhiloN = 5;
        private int _lastPolicyIndex = 0;

        private sealed class Chopstick
        {
            public readonly object Mtx = new object();
            public int Index { get; }
            public Chopstick(int index) { Index = index; }
        }

        private sealed class Philosopher
        {
            private readonly Func<int> _delayMs;
            private readonly string _policyName;
            private readonly SemaphoreSlim? _butler;
            private readonly bool _useOrder;

            public int Id { get; }
            public Chopstick Left { get; }
            public Chopstick Right { get; }
            public volatile PhiloState State;

            public Philosopher(int id, Chopstick left, Chopstick right,
                               Func<int> delayMs, string policyName,
                               SemaphoreSlim? butler, bool useOrder)
            {
                Id = id; Left = left; Right = right;
                _delayMs = delayMs;
                _policyName = policyName;
                _butler = butler;
                _useOrder = useOrder;
                State = PhiloState.Thinking;
            }

            public async Task RunAsync(CancellationToken ct, Action<int, PhiloState>? onState = null)
            {
                while (!ct.IsCancellationRequested)
                {
                    // Pensar
                    State = PhiloState.Thinking; onState?.Invoke(Id, State);
                    await Task.Delay(_delayMs(), ct);

                    // Hambre
                    State = PhiloState.Hungry; onState?.Invoke(Id, State);

                    if (_policyName.StartsWith("Mayordomo"))
                        await (_butler!).WaitAsync(ct);

                    try
                    {
                        // Orden total para evitar espera circular
                        var first = Left;
                        var second = Right;
                        if (_useOrder && Right.Index < Left.Index)
                            (first, second) = (Right, Left);

                        bool gotFirst = false, gotSecond = false;
                        try
                        {
                            Monitor.Enter(first.Mtx, ref gotFirst);
                            State = PhiloState.Blocked; onState?.Invoke(Id, State);

                            Monitor.Enter(second.Mtx, ref gotSecond);

                            State = PhiloState.Eating; onState?.Invoke(Id, State);
                            await Task.Delay(_delayMs(), ct);
                        }
                        finally
                        {
                            if (gotSecond) Monitor.Exit(second.Mtx);
                            if (gotFirst) Monitor.Exit(first.Mtx);
                        }
                    }
                    finally
                    {
                        if (_policyName.StartsWith("Mayordomo"))
                            _butler!.Release();
                    }
                }
            }
        }

        private void SetupPhilosophersTab()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(8)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            tabPhilosophers.Controls.Add(root);

            // Panel izquierdo
            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7, // 7 filas
                Padding = new Padding(6)
            };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            for (int i = 0; i < 7; i++) left.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            left.Controls.Add(new Label { Text = "Filósofos:", AutoSize = true }, 0, 0);
            nudPhilos = new NumericUpDown { Minimum = 3, Maximum = 20, Value = 5, Dock = DockStyle.Fill };
            left.Controls.Add(nudPhilos, 1, 0);

            left.Controls.Add(new Label { Text = "Política:", AutoSize = true }, 0, 1);
            cboPhiloPolicy = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cboPhiloPolicy.Items.AddRange(new object[]
            {
                "Sin prevención (posible deadlock)",
                "Orden total (evita ciclo)",
                "Mayordomo (Semaphore N-1)"
            });
            cboPhiloPolicy.SelectedIndex = 0;
            left.Controls.Add(cboPhiloPolicy, 1, 1);

            left.Controls.Add(new Label { Text = "Velocidad (ms):", AutoSize = true }, 0, 2);
            trkSpeed = new TrackBar { Minimum = 10, Maximum = 200, Value = 80, TickFrequency = 10, Dock = DockStyle.Fill };
            left.Controls.Add(trkSpeed, 1, 2);

            btnPhiloStart = new Button { Text = "▶ Iniciar", Dock = DockStyle.Fill };
            btnPhiloStop = new Button { Text = "■ Detener", Dock = DockStyle.Fill, Enabled = false };
            left.Controls.Add(btnPhiloStart, 0, 3);
            left.Controls.Add(btnPhiloStop, 1, 3);

            // Deadlocks + Recuperación (fila 4)
            left.Controls.Add(new Label { Text = "Deadlocks:", AutoSize = true }, 0, 4);
            var pnlDl = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            lblPhiloDeadlocks = new Label { Text = "0", AutoSize = true, Padding = new Padding(6, 6, 0, 0) };
            btnPhiloRecover = new Button { Text = "↻ Recuperar", AutoSize = true, Enabled = false };
            btnPhiloRecover.Click += async (s, e) => await RecoverDeadlockAsync();
            pnlDl.Controls.Add(lblPhiloDeadlocks);
            pnlDl.Controls.Add(btnPhiloRecover);
            left.Controls.Add(pnlDl, 1, 4);

            // Eventos (filas 5 y 6)
            left.Controls.Add(new Label { Text = "Eventos:", AutoSize = true }, 0, 5);
            lvPhiloEvents = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, Height = 200 };
            lvPhiloEvents.Columns.Add("Hora", 80);
            lvPhiloEvents.Columns.Add("Filósofo", 80);
            lvPhiloEvents.Columns.Add("Estado", 120);
            left.Controls.Add(lvPhiloEvents, 0, 6);
            left.SetColumnSpan(lvPhiloEvents, 2);

            root.Controls.Add(left, 0, 0);

            // Mesa dibujada
            pnlTable = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            SetDoubleBuffered(pnlTable, true);
            pnlTable.Paint += PnlTable_Paint;
            root.Controls.Add(pnlTable, 1, 0);

            // Timer UI: repintar + detector
            uiTimerPhilo = new System.Windows.Forms.Timer { Interval = 100 };
            uiTimerPhilo.Tick += (s, e) =>
            {
                pnlTable.Invalidate();
                CheckDeadlock();
            };

            // Eventos de botones
            btnPhiloStart.Click += async (s, e) => await StartPhilosophersAsync();
            btnPhiloStop.Click += (s, e) => _philoCts?.Cancel();
        }

        private static void SetDoubleBuffered(Control c, bool value)
        {
            var prop = typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            prop?.SetValue(c, value, null);
        }

        private async Task StartPhilosophersAsync()
        {
            if (_philoCts != null) return; // ya está corriendo

            int n = (int)nudPhilos.Value;
            string policy = cboPhiloPolicy.SelectedItem?.ToString() ?? "Sin prevención (posible deadlock)";
            bool useOrder = policy.StartsWith("Orden total");
            bool useButler = policy.StartsWith("Mayordomo");

            _philoCts = new CancellationTokenSource();

            // Guardar config y resetear detector local
            _lastPhiloN = n;
            _lastPolicyIndex = cboPhiloPolicy.SelectedIndex;
            _philoDeadlocks = 0;
            lblPhiloDeadlocks.Text = "0";
            btnPhiloRecover.Enabled = false;
            _philoNoProgressSw.Reset();
            _lastEatingCount = 0;

            // Crear palillos y filósofos
            _sticks = Enumerable.Range(0, n).Select(i => new Chopstick(i)).ToArray();
            _philos = new Philosopher[n];
            _butler = useButler ? new SemaphoreSlim(n - 1, n - 1) : null;

            Func<int> delay = () => Math.Max(10, trkSpeed.Value);
            for (int i = 0; i < n; i++)
            {
                var left = _sticks[i];
                var right = _sticks[(i + 1) % n];
                _philos[i] = new Philosopher(i, left, right, delay, policy, _butler, useOrder);
            }

            // UI
            btnPhiloStart.Enabled = false;
            btnPhiloStop.Enabled = true;
            lvPhiloEvents.Items.Clear();
            uiTimerPhilo.Start();

            // Correr tareas
            var tasks = _philos.Select(p => p.RunAsync(_philoCts.Token, OnPhiloState)).ToArray();
            try { await Task.WhenAll(tasks); }
            catch (OperationCanceledException) { /* normal */ }
            finally
            {
                uiTimerPhilo.Stop();
                _philoCts?.Dispose();
                _philoCts = null;
                btnPhiloStart.Enabled = true;
                btnPhiloStop.Enabled = false;
                btnPhiloRecover.Enabled = false;
            }
        }

        private void OnPhiloState(int id, PhiloState st)
        {
            if (lvPhiloEvents.IsHandleCreated)
            {
                lvPhiloEvents.BeginInvoke(new Action(() =>
                {
                    var it = new ListViewItem(DateTime.Now.ToString("HH:mm:ss"));
                    it.SubItems.Add($"P{id}");
                    it.SubItems.Add(st.ToString());
                    lvPhiloEvents.Items.Insert(0, it);
                    if (lvPhiloEvents.Items.Count > 200)
                        lvPhiloEvents.Items.RemoveAt(lvPhiloEvents.Items.Count - 1);
                }));
            }
        }

        private void PnlTable_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            if (_philos == null)
            {
                var centerMsg = "Presiona ▶ Iniciar para comenzar";
                using var f = new Font(FontFamily.GenericSansSerif, 12, FontStyle.Italic);
                var sz = g.MeasureString(centerMsg, f);
                g.DrawString(centerMsg, f, Brushes.Gray,
                    (pnlTable.Width - sz.Width) / 2, (pnlTable.Height - sz.Height) / 2);
                return;
            }

            int n = _philos.Length;
            float cx = pnlTable.ClientSize.Width / 2f;
            float cy = pnlTable.ClientSize.Height / 2f;
            float radius = Math.Min(cx, cy) - 40f;

            // Mesa
            using (var tableBrush = new SolidBrush(Color.FromArgb(240, 240, 240)))
            using (var tablePen = new Pen(Color.DarkGray, 2))
            {
                g.FillEllipse(tableBrush, cx - radius, cy - radius, radius * 2, radius * 2);
                g.DrawEllipse(tablePen, cx - radius, cy - radius, radius * 2, radius * 2);
            }

            // Filósofos
            for (int i = 0; i < n; i++)
            {
                float angle = (float)(-Math.PI / 2 + i * (2 * Math.PI / n));
                float px = cx + (float)Math.Cos(angle) * (radius - 30);
                float py = cy + (float)Math.Sin(angle) * (radius - 30);

                Brush b = Brushes.SteelBlue;
                switch (_philos[i].State)
                {
                    case PhiloState.Thinking: b = Brushes.SteelBlue; break;
                    case PhiloState.Hungry: b = Brushes.Goldenrod; break;
                    case PhiloState.Eating: b = Brushes.SeaGreen; break;
                    case PhiloState.Blocked: b = Brushes.IndianRed; break;
                }

                float r = 18f;
                g.FillEllipse(b, px - r, py - r, r * 2, r * 2);
                g.DrawEllipse(Pens.Black, px - r, py - r, r * 2, r * 2);

                var label = $"P{i}";
                var sz = g.MeasureString(label, this.Font);
                g.DrawString(label, this.Font, Brushes.Black, px - sz.Width / 2, py - r - sz.Height - 2);
            }

            // Palillos
            using var chopPenFree = new Pen(Color.DimGray, 4);
            using var chopPenHeld = new Pen(Color.DarkRed, 4);
            for (int i = 0; i < n; i++)
            {
                float a1 = (float)(-Math.PI / 2 + i * (2 * Math.PI / n));
                float a2 = (float)(-Math.PI / 2 + (i + 1) * (2 * Math.PI / n));
                var midA = (a1 + a2) / 2f;

                float rx1 = cx + (float)Math.Cos(midA) * (radius - 10);
                float ry1 = cy + (float)Math.Sin(midA) * (radius - 10);
                float rx2 = cx + (float)Math.Cos(midA) * (radius - 35);
                float ry2 = cy + (float)Math.Sin(midA) * (radius - 35);

                bool held = _philos[i].State == PhiloState.Eating ||
                            _philos[(i + 1) % n].State == PhiloState.Eating;

                g.DrawLine(held ? chopPenHeld : chopPenFree, rx1, ry1, rx2, ry2);
            }

            // Leyenda
            DrawLegend(g, 10, 10 + 0 * 20, 12, Color.SteelBlue, "Pensando");
            DrawLegend(g, 10, 10 + 1 * 20, 12, Color.Goldenrod, "Hambriento");
            DrawLegend(g, 10, 10 + 2 * 20, 12, Color.SeaGreen, "Comiendo");
            DrawLegend(g, 10, 10 + 3 * 20, 12, Color.IndianRed, "Bloqueado");
        }

        private static void DrawLegend(Graphics g, int x, int y, int size, Color c, string text)
        {
            using var b = new SolidBrush(c);
            g.FillRectangle(b, x, y, size, size);
            g.DrawRectangle(Pens.Black, x, y, size, size);
            g.DrawString(text, SystemFonts.DefaultFont, Brushes.Black, x + size + 6, y - 2);
        }

        // Detector de deadlocks
        // Regla: si nadie come por >=1500ms y la mayoría está Waiting (Hungry/Blocked)
        private void CheckDeadlock()
        {
            if (_philos == null || _philos.Length == 0) return;

            int eating = 0, hungryOrBlocked = 0;
            foreach (var p in _philos)
            {
                if (p.State == PhiloState.Eating) eating++;
                else if (p.State == PhiloState.Hungry || p.State == PhiloState.Blocked) hungryOrBlocked++;
            }

            if (eating > 0 || _lastEatingCount > 0)
                _philoNoProgressSw.Restart();
            _lastEatingCount = eating;

            if (!_philoNoProgressSw.IsRunning)
                _philoNoProgressSw.Start();

            bool majorityWaiting = hungryOrBlocked >= Math.Max(2, _philos.Length - 1);
            bool timeout = _philoNoProgressSw.ElapsedMilliseconds >= 1500;

            if (eating == 0 && majorityWaiting && timeout)
            {
                // Contador local
                _philoDeadlocks++;
                lblPhiloDeadlocks.Text = _philoDeadlocks.ToString();
                btnPhiloRecover.Enabled = true;

                // >>>>>>>> CONEXIÓN DASHBOARD (Filósofos) <<<<<<<<
                // Sumar 1 deadlock global y actualizar KPI + gráfica.
                UpdateDashboardPartial(deadlocksDelta: 1);
                LogEvent("Filósofos", "Deadlock detectado");

                _philoNoProgressSw.Restart();

                if (lvPhiloEvents.IsHandleCreated)
                {
                    lvPhiloEvents.BeginInvoke(new Action(() =>
                    {
                        var it = new ListViewItem(DateTime.Now.ToString("HH:mm:ss"));
                        it.SubItems.Add("—");
                        it.SubItems.Add("Deadlock detectado");
                        lvPhiloEvents.Items.Insert(0, it);
                        if (lvPhiloEvents.Items.Count > 200)
                            lvPhiloEvents.Items.RemoveAt(lvPhiloEvents.Items.Count - 1);
                    }));
                }
            }
        }

        private async Task RecoverDeadlockAsync()
        {
            btnPhiloRecover.Enabled = false;
            _philoCts?.Cancel();

            try { await Task.Delay(200); } catch { /* no-op */ }

            nudPhilos.Value = Math.Min(Math.Max(_lastPhiloN, nudPhilos.Minimum), nudPhilos.Maximum);
            cboPhiloPolicy.SelectedIndex = _lastPolicyIndex;

            LogEvent("Filósofos", "Recuperación solicitada (reinicio de simulación)");
            await StartPhilosophersAsync();
        }

        // ===============================
        // === Banquero ==================
        // ===============================
        private NumericUpDown nudBankerProc;
        private NumericUpDown nudBankerRes;
        private DataGridView dgvMax, dgvAlloc, dgvAvail, dgvNeed;
        private Button btnBankerCheck, btnBankerSim, btnBankerRandom, btnBankerClear;
        private ListView lvBankerSeq;
        private Label lblBankerResult;
        private int[]? _lastSafeSeq;

        private void SetupBankerTab()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(8)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            tabBanker.Controls.Add(root);

            // --- Panel superior: controles y acciones ---
            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

            top.Controls.Add(new Label { Text = "Procesos (m):", AutoSize = true, Padding = new Padding(0, 8, 4, 0) });
            nudBankerProc = new NumericUpDown { Minimum = 1, Maximum = 12, Value = 5, Width = 60 };
            top.Controls.Add(nudBankerProc);

            top.Controls.Add(new Label { Text = "Recursos (n):", AutoSize = true, Padding = new Padding(12, 8, 4, 0) });
            nudBankerRes = new NumericUpDown { Minimum = 1, Maximum = 10, Value = 3, Width = 60 };
            top.Controls.Add(nudBankerRes);

            var btnResize = new Button { Text = "Aplicar tamaño", AutoSize = true };
            btnResize.Click += (s, e) => ResizeBankerGrids();
            top.Controls.Add(btnResize);

            btnBankerRandom = new Button { Text = "Llenar aleatorio", AutoSize = true };
            btnBankerRandom.Click += (s, e) => RandomizeBanker();
            top.Controls.Add(btnBankerRandom);

            btnBankerClear = new Button { Text = "Limpiar", AutoSize = true };
            btnBankerClear.Click += (s, e) => ClearBanker();
            top.Controls.Add(btnBankerClear);

            btnBankerCheck = new Button { Text = "Probar seguridad", AutoSize = true };
            btnBankerCheck.Click += (s, e) => CheckBankerSafety();
            top.Controls.Add(btnBankerCheck);

            btnBankerSim = new Button { Text = "Simular ejecución", AutoSize = true, Enabled = false };
            btnBankerSim.Click += (s, e) => SimulateBanker();
            top.Controls.Add(btnBankerSim);

            lblBankerResult = new Label { Text = "Estado: —", AutoSize = true, ForeColor = Color.DimGray, Padding = new Padding(12, 8, 0, 0) };
            top.Controls.Add(lblBankerResult);

            root.Controls.Add(top, 0, 0);
            root.SetColumnSpan(top, 2);

            // --- Panel izquierdo: matrices Max y Asignado ---
            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(4) };
            for (int i = 0; i < 4; i++) left.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            left.Controls.Add(new Label { Text = "Max (m × n)", AutoSize = true }, 0, 0);
            dgvMax = CreateMatrixGrid();
            left.Controls.Add(dgvMax, 0, 1);

            left.Controls.Add(new Label { Text = "Asignado (m × n)", AutoSize = true }, 0, 2);
            dgvAlloc = CreateMatrixGrid();
            left.Controls.Add(dgvAlloc, 0, 3);

            root.Controls.Add(left, 0, 1);

            // --- Panel derecho: Disponibles y Need, y Secuencia ---
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(4) };
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 35f));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 35f));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 30f));

            right.Controls.Add(new Label { Text = "Disponibles (1 × n)", AutoSize = true }, 0, 0);
            dgvAvail = CreateMatrixGrid(1, 3);
            right.Controls.Add(dgvAvail, 0, 1);

            right.Controls.Add(new Label { Text = "Need = Max − Asignado (m × n)", AutoSize = true }, 0, 2);
            dgvNeed = CreateMatrixGrid();
            dgvNeed.ReadOnly = true;
            right.Controls.Add(dgvNeed, 0, 3);

            right.Controls.Add(new Label { Text = "Secuencia segura", AutoSize = true }, 0, 4);
            lvBankerSeq = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
            lvBankerSeq.Columns.Add("Paso", 60);
            lvBankerSeq.Columns.Add("Proceso", 120);
            right.Controls.Add(lvBankerSeq, 0, 5);

            root.Controls.Add(right, 1, 1);

            // Tamaño inicial
            ResizeBankerGrids();
        }

        private DataGridView CreateMatrixGrid(int rows = 3, int cols = 3)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersWidth = 60,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                MultiSelect = false
            };
            // Columnas iniciales
            for (int j = 0; j < cols; j++)
            {
                g.Columns.Add($"C{j}", $"R{j}");
                g.Columns[j].ValueType = typeof(int);
            }
            g.Rows.Add(rows);
            for (int i = 0; i < rows; i++) g.Rows[i].HeaderCell.Value = $"P{i}";
            return g;
        }

        private void ResizeBankerGrids()
        {
            int m = (int)nudBankerProc.Value;
            int n = (int)nudBankerRes.Value;

            void ensureShape(DataGridView g, int rows, int cols, bool rowHeaders = true, bool nameCols = true)
            {
                // columnas
                while (g.Columns.Count < cols) g.Columns.Add($"C{g.Columns.Count}", $"R{g.Columns.Count}");
                while (g.Columns.Count > cols) g.Columns.RemoveAt(g.Columns.Count - 1);
                // filas
                while (g.Rows.Count < rows) g.Rows.Add();
                while (g.Rows.Count > rows) g.Rows.RemoveAt(g.Rows.Count - 1);
                // headers
                if (rowHeaders)
                {
                    for (int i = 0; i < rows; i++) g.Rows[i].HeaderCell.Value = $"P{i}";
                }
                if (nameCols)
                {
                    for (int j = 0; j < cols; j++) g.Columns[j].HeaderText = $"R{j}";
                }
            }

            ensureShape(dgvMax, m, n);
            ensureShape(dgvAlloc, m, n);
            ensureShape(dgvNeed, m, n);
            ensureShape(dgvAvail, 1, n, rowHeaders: false);
        }

        private sealed class BankerState
        {
            public int M { get; }
            public int N { get; }
            public int[,] Max { get; }
            public int[,] Alloc { get; }
            public int[,] Need { get; }
            public int[] Avail { get; }

            public BankerState(int m, int n, int[,] max, int[,] alloc, int[] avail)
            {
                M = m; N = n;
                Max = max; Alloc = alloc; Avail = avail;
                Need = new int[m, n];
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                        Need[i, j] = Max[i, j] - Alloc[i, j];
            }
        }

        private static class BankerEngine
        {
            // Devuelve true si hay estado seguro y llena sequence con el orden seguro (indices de proceso)
            public static bool IsSafe(BankerState s, out int[] sequence)
            {
                int m = s.M, n = s.N;
                var work = (int[])s.Avail.Clone();
                var finish = new bool[m];
                var seq = new int[m];
                int k = 0;

                // Validaciones básicas
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                        if (s.Need[i, j] < 0) { sequence = Array.Empty<int>(); return false; } // Alloc > Max

                bool progress;
                do
                {
                    progress = false;
                    for (int i = 0; i < m; i++)
                    {
                        if (finish[i]) continue;
                        bool can = true;
                        for (int j = 0; j < n; j++)
                            if (s.Need[i, j] > work[j]) { can = false; break; }
                        if (can)
                        {
                            // "ejecuta" i
                            for (int j = 0; j < n; j++)
                                work[j] += s.Alloc[i, j];
                            finish[i] = true;
                            seq[k++] = i;
                            progress = true;
                        }
                    }
                } while (progress);

                if (finish.All(x => x))
                {
                    sequence = seq;
                    return true;
                }
                sequence = Array.Empty<int>();
                return false;
            }
        }

        private BankerState? ReadBankerStateFromUi(out string error)
        {
            error = "";
            int m = (int)nudBankerProc.Value;
            int n = (int)nudBankerRes.Value;

            int[,] readMatrix(DataGridView g, int rows, int cols)
            {
                var mat = new int[rows, cols];
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++)
                    {
                        var val = g.Rows[i].Cells[j].Value?.ToString();
                        if (string.IsNullOrWhiteSpace(val)) val = "0";
                        if (!int.TryParse(val, out int x) || x < 0) throw new Exception($"Valor inválido en ({i},{j}).");
                        mat[i, j] = x;
                    }
                return mat;
            }

            int[] readRow(DataGridView g, int cols)
            {
                var v = new int[cols];
                for (int j = 0; j < cols; j++)
                {
                    var val = g.Rows[0].Cells[j].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(val)) val = "0";
                    if (!int.TryParse(val, out int x) || x < 0) throw new Exception($"Disponible inválido en recurso R{j}.");
                    v[j] = x;
                }
                return v;
            }

            try
            {
                var max = readMatrix(dgvMax, m, n);
                var alloc = readMatrix(dgvAlloc, m, n);
                var avail = readRow(dgvAvail, n);

                // Need derivado y validación Alloc<=Max
                var state = new BankerState(m, n, max, alloc, avail);
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                        if (state.Need[i, j] < 0)
                            throw new Exception($"Asignado supera Max en P{i}, R{j}.");

                // Mostrar Need
                WriteMatrixToGrid(dgvNeed, state.Need);

                return state;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        private void WriteMatrixToGrid(DataGridView g, int[,] mat)
        {
            int rows = mat.GetLength(0), cols = mat.GetLength(1);
            // asegurar tamaño
            while (g.Columns.Count < cols) g.Columns.Add($"C{g.Columns.Count}", $"R{g.Columns.Count}");
            while (g.Columns.Count > cols) g.Columns.RemoveAt(g.Columns.Count - 1);
            while (g.Rows.Count < rows) g.Rows.Add();
            while (g.Rows.Count > rows) g.Rows.RemoveAt(g.Rows.Count - 1);

            for (int i = 0; i < rows; i++)
            {
                if (g.RowHeadersVisible) g.Rows[i].HeaderCell.Value = $"P{i}";
                for (int j = 0; j < cols; j++)
                    g.Rows[i].Cells[j].Value = mat[i, j];
            }
        }

        private void CheckBankerSafety()
        {
            if (dgvMax.IsCurrentCellInEditMode) dgvMax.EndEdit();
            if (dgvAlloc.IsCurrentCellInEditMode) dgvAlloc.EndEdit();
            if (dgvAvail.IsCurrentCellInEditMode) dgvAvail.EndEdit();

            var state = ReadBankerStateFromUi(out string err);
            if (state == null)
            {
                lblBankerResult.Text = $"Estado: Error - {err}";
                lblBankerResult.ForeColor = Color.Firebrick;
                btnBankerSim.Enabled = false;
                LogEvent("Banquero", $"Error: {err}");
                return;
            }

            if (BankerEngine.IsSafe(state, out var seq))
            {
                _lastSafeSeq = seq;
                lblBankerResult.Text = "Estado: SEGURO";
                lblBankerResult.ForeColor = Color.SeaGreen;
                btnBankerSim.Enabled = true;

                lvBankerSeq.Items.Clear();
                for (int i = 0; i < seq.Length; i++)
                {
                    var it = new ListViewItem((i + 1).ToString());
                    it.SubItems.Add($"P{seq[i]}");
                    lvBankerSeq.Items.Add(it);
                }

                // >>>>>>>> CONEXIÓN DASHBOARD (Banquero) <<<<<<<<
                LogEvent("Banquero", "Resultado: SEGURO");
            }
            else
            {
                _lastSafeSeq = null;
                lblBankerResult.Text = "Estado: NO SEGURO (posible deadlock si se concede una solicitud peligrosa)";
                lblBankerResult.ForeColor = Color.IndianRed;
                btnBankerSim.Enabled = false;
                lvBankerSeq.Items.Clear();

                // >>>>>>>> CONEXIÓN DASHBOARD (Banquero) <<<<<<<<
                LogEvent("Banquero", "Resultado: NO SEGURO");
                // Nota: NO incrementamos deadlocks porque Banquero es evitación, no detección real.
            }
        }

        private async void SimulateBanker()
        {
            var state = ReadBankerStateFromUi(out string err);
            if (state == null || _lastSafeSeq == null)
            {
                MessageBox.Show(this, "Primero ejecuta 'Probar seguridad' y asegúrate de que sea SEGURO.",
                    "Banquero", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Animación simple: resalta cada proceso de la secuencia segura
            foreach (ListViewItem it in lvBankerSeq.Items) it.BackColor = Color.White;
            for (int step = 0; step < _lastSafeSeq.Length; step++)
            {
                int p = _lastSafeSeq[step];
                var item = lvBankerSeq.Items[step];
                item.BackColor = Color.Khaki;
                lvBankerSeq.EnsureVisible(step);
                await Task.Delay(600);

                // "ejecuta" P: libera su asignación a work (solo visual: disponibles crecen)
                for (int j = 0; j < state.N; j++)
                    dgvAvail.Rows[0].Cells[j].Value =
                        (int.Parse(dgvAvail.Rows[0].Cells[j].Value?.ToString() ?? "0")) + state.Alloc[p, j];

                item.BackColor = Color.PaleGreen;
                await Task.Delay(300);
            }

            LogEvent("Banquero", "Simulación de secuencia segura completada");
            MessageBox.Show(this, "Simulación terminada. Todos los procesos finalizaron en estado seguro.", "Banquero",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RandomizeBanker()
        {
            var rnd = new Random();
            int m = (int)nudBankerProc.Value;
            int n = (int)nudBankerRes.Value;

            // Max aleatorio pequeño para que sea legible
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                    dgvMax.Rows[i].Cells[j].Value = rnd.Next(3, 10); // [3..9]

            // Asignado <= Max
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                {
                    int mx = int.Parse(dgvMax.Rows[i].Cells[j].Value.ToString()!);
                    dgvAlloc.Rows[i].Cells[j].Value = rnd.Next(0, Math.Max(1, mx));
                }

            // Disponibles razonables
            for (int j = 0; j < n; j++)
                dgvAvail.Rows[0].Cells[j].Value = rnd.Next(1, 8);

            // Actualiza Need
            var state = ReadBankerStateFromUi(out _);
            if (state != null) WriteMatrixToGrid(dgvNeed, state.Need);

            lblBankerResult.Text = "Estado: —";
            lblBankerResult.ForeColor = Color.DimGray;
            lvBankerSeq.Items.Clear();
            btnBankerSim.Enabled = false;

            LogEvent("Banquero", "Matrices generadas aleatoriamente");
        }

        private void ClearBanker()
        {
            foreach (DataGridView g in new[] { dgvMax, dgvAlloc, dgvAvail, dgvNeed })
            {
                foreach (DataGridViewRow row in g.Rows)
                    foreach (DataGridViewCell cell in row.Cells)
                        cell.Value = null;
            }
            lblBankerResult.Text = "Estado: —";
            lblBankerResult.ForeColor = Color.DimGray;
            lvBankerSeq.Items.Clear();
            btnBankerSim.Enabled = false;

            LogEvent("Banquero", "Limpieza de matrices");
        }
    }
}
