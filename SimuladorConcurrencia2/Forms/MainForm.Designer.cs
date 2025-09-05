namespace SimuladorConcurrencia2
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            tabControlMain = new TabControl();
            tabDashboard = new TabPage();
            tabRace = new TabPage();
            tabPhilosophers = new TabPage();
            tabBanker = new TabPage();
            tabDetector = new TabPage();
            tabConfig = new TabPage();
            statusStrip1 = new StatusStrip();
            lblThreads = new ToolStripStatusLabel();
            lblDeadlocks = new ToolStripStatusLabel();
            lblLatency = new ToolStripStatusLabel();
            btnStart = new Button();
            btnStop = new Button();
            tabControlMain.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // tabControlMain
            // 
            tabControlMain.Controls.Add(tabDashboard);
            tabControlMain.Controls.Add(tabRace);
            tabControlMain.Controls.Add(tabPhilosophers);
            tabControlMain.Controls.Add(tabBanker);
            tabControlMain.Controls.Add(tabDetector);
            tabControlMain.Controls.Add(tabConfig);
            tabControlMain.Location = new Point(0, 0);
            tabControlMain.Name = "tabControlMain";
            tabControlMain.SelectedIndex = 0;
            tabControlMain.Size = new Size(1317, 571);
            tabControlMain.TabIndex = 0;
            // 
            // tabDashboard
            // 
            tabDashboard.Location = new Point(4, 29);
            tabDashboard.Name = "tabDashboard";
            tabDashboard.Padding = new Padding(3);
            tabDashboard.Size = new Size(1309, 538);
            tabDashboard.TabIndex = 0;
            tabDashboard.Text = "Dashboard";
            tabDashboard.UseVisualStyleBackColor = true;
            tabDashboard.Click += tabPage1_Click;
            // 
            // tabRace
            // 
            tabRace.Location = new Point(4, 29);
            tabRace.Name = "tabRace";
            tabRace.Padding = new Padding(3);
            tabRace.Size = new Size(1119, 538);
            tabRace.TabIndex = 1;
            tabRace.Text = "Race Condition";
            tabRace.UseVisualStyleBackColor = true;
            // 
            // tabPhilosophers
            // 
            tabPhilosophers.Location = new Point(4, 29);
            tabPhilosophers.Name = "tabPhilosophers";
            tabPhilosophers.Padding = new Padding(3);
            tabPhilosophers.Size = new Size(1119, 538);
            tabPhilosophers.TabIndex = 2;
            tabPhilosophers.Text = "Filósofos";
            tabPhilosophers.UseVisualStyleBackColor = true;
            // 
            // tabBanker
            // 
            tabBanker.Location = new Point(4, 29);
            tabBanker.Name = "tabBanker";
            tabBanker.Padding = new Padding(3);
            tabBanker.Size = new Size(1119, 538);
            tabBanker.TabIndex = 3;
            tabBanker.Text = "Banquero";
            tabBanker.UseVisualStyleBackColor = true;
            // 
            // tabDetector
            // 
            tabDetector.Location = new Point(4, 29);
            tabDetector.Name = "tabDetector";
            tabDetector.Padding = new Padding(3);
            tabDetector.Size = new Size(1119, 538);
            tabDetector.TabIndex = 4;
            tabDetector.Text = "Detector";
            tabDetector.UseVisualStyleBackColor = true;
            // 
            // tabConfig
            // 
            tabConfig.Location = new Point(4, 29);
            tabConfig.Name = "tabConfig";
            tabConfig.Padding = new Padding(3);
            tabConfig.Size = new Size(1119, 538);
            tabConfig.TabIndex = 5;
            tabConfig.Text = "Config";
            tabConfig.UseVisualStyleBackColor = true;
            // 
            // statusStrip1
            // 
            statusStrip1.Dock = DockStyle.None;
            statusStrip1.ImageScalingSize = new Size(20, 20);
            statusStrip1.Items.AddRange(new ToolStripItem[] { lblThreads, lblDeadlocks, lblLatency });
            statusStrip1.Location = new Point(31, 590);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(470, 26);
            statusStrip1.TabIndex = 0;
            statusStrip1.Text = "statusStrip1";
            // 
            // lblThreads
            // 
            lblThreads.Name = "lblThreads";
            lblThreads.Size = new Size(151, 20);
            lblThreads.Text = "toolStripStatusLabel1";
            // 
            // lblDeadlocks
            // 
            lblDeadlocks.Name = "lblDeadlocks";
            lblDeadlocks.Size = new Size(151, 20);
            lblDeadlocks.Text = "toolStripStatusLabel2";
            // 
            // lblLatency
            // 
            lblLatency.Name = "lblLatency";
            lblLatency.Size = new Size(151, 20);
            lblLatency.Text = "toolStripStatusLabel3";
            // 
            // btnStart
            // 
            btnStart.Location = new Point(611, 619);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(94, 29);
            btnStart.TabIndex = 1;
            btnStart.Text = "Iniciar";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click_1;
            // 
            // btnStop
            // 
            btnStop.Location = new Point(733, 619);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(94, 29);
            btnStop.TabIndex = 2;
            btnStop.Text = "Detener";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Click += btnStop_Click_1;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1329, 699);
            Controls.Add(btnStop);
            Controls.Add(btnStart);
            Controls.Add(statusStrip1);
            Controls.Add(tabControlMain);
            Name = "MainForm";
            Text = "Form1";
            tabControlMain.ResumeLayout(false);
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TabControl tabControlMain;
        private TabPage tabDashboard;
        private TabPage tabRace;
        private TabPage tabPhilosophers;
        private TabPage tabBanker;
        private TabPage tabDetector;
        private TabPage tabConfig;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel lblThreads;
        private ToolStripStatusLabel lblDeadlocks;
        private ToolStripStatusLabel lblLatency;
        private Button btnStart;
        private Button btnStop;
    }
}
