namespace ProjekatZastita
{
    partial class Form1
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
            lblTarget = new Label();
            txtTargetDir = new TextBox();
            btnBrowseTarget = new Button();
            btnToggleFsw = new Button();
            lblEncoded = new Label();
            txtEncodedDir = new TextBox();
            lblReceived = new Label();
            txtReceivedDir = new TextBox();
            lblCipher = new Label();
            cmbCipher = new ComboBox();
            lblHash = new Label();
            cmbHash = new ComboBox();
            lblKey = new Label();
            txtKey = new TextBox();
            btnEncodeFile = new Button();
            btnDecodeFile = new Button();
            grpTcp = new GroupBox();
            btnSend = new Button();
            btnListen = new Button();
            nudPort = new NumericUpDown();
            lblPort = new Label();
            nudDestPort = new NumericUpDown();
            lblDestPort = new Label();
            txtHost = new TextBox();
            lblHost = new Label();
            txtLog = new TextBox();
            grpTcp.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudPort).BeginInit();
            SuspendLayout();
            // 
            // lblTarget
            // 
            lblTarget.AutoSize = true;
            lblTarget.Location = new Point(12, 15);
            lblTarget.Name = "lblTarget";
            lblTarget.Size = new Size(97, 20);
            lblTarget.TabIndex = 0;
            lblTarget.Text = "Target folder:";
            // 
            // txtTargetDir
            // 
            txtTargetDir.Location = new Point(132, 12);
            txtTargetDir.Name = "txtTargetDir";
            txtTargetDir.Size = new Size(498, 27);
            txtTargetDir.TabIndex = 1;
            // 
            // btnBrowseTarget
            // 
            btnBrowseTarget.Location = new Point(636, 11);
            btnBrowseTarget.Name = "btnBrowseTarget";
            btnBrowseTarget.Size = new Size(75, 25);
            btnBrowseTarget.TabIndex = 2;
            btnBrowseTarget.Text = "Browse";
            btnBrowseTarget.UseVisualStyleBackColor = true;
            btnBrowseTarget.Click += new System.EventHandler(this.btnBrowseTarget_Click);
            // 
            // btnToggleFsw
            // 
            btnToggleFsw.Location = new Point(717, 11);
            btnToggleFsw.Name = "btnToggleFsw";
            btnToggleFsw.Size = new Size(75, 25);
            btnToggleFsw.TabIndex = 3;
            btnToggleFsw.Text = "Start FSW";
            btnToggleFsw.UseVisualStyleBackColor = true;
            btnToggleFsw.Click += new System.EventHandler(this.btnToggleFsw_Click);
            // 
            // lblEncoded
            // 
            lblEncoded.AutoSize = true;
            lblEncoded.Location = new Point(12, 50);
            lblEncoded.Name = "lblEncoded";
            lblEncoded.Size = new Size(114, 20);
            lblEncoded.TabIndex = 4;
            lblEncoded.Text = "Encoded folder:";
            // 
            // txtEncodedDir
            // 
            txtEncodedDir.Location = new Point(132, 47);
            txtEncodedDir.Name = "txtEncodedDir";
            txtEncodedDir.Size = new Size(660, 27);
            txtEncodedDir.TabIndex = 5;
            // 
            // lblReceived
            // 
            lblReceived.AutoSize = true;
            lblReceived.Location = new Point(12, 85);
            lblReceived.Name = "lblReceived";
            lblReceived.Size = new Size(116, 20);
            lblReceived.TabIndex = 6;
            lblReceived.Text = "Received folder:";
            // 
            // txtReceivedDir
            // 
            txtReceivedDir.Location = new Point(132, 82);
            txtReceivedDir.Name = "txtReceivedDir";
            txtReceivedDir.Size = new Size(660, 27);
            txtReceivedDir.TabIndex = 7;
            // 
            // lblCipher
            // 
            lblCipher.AutoSize = true;
            lblCipher.Location = new Point(12, 120);
            lblCipher.Name = "lblCipher";
            lblCipher.Size = new Size(52, 20);
            lblCipher.TabIndex = 8;
            lblCipher.Text = "Cipher";
            // 
            // cmbCipher
            // 
            cmbCipher.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCipher.FormattingEnabled = true;
            cmbCipher.Location = new Point(110, 117);
            cmbCipher.Name = "cmbCipher";
            cmbCipher.Size = new Size(160, 28);
            cmbCipher.TabIndex = 9;
            // 
            // lblHash
            // 
            lblHash.AutoSize = true;
            lblHash.Location = new Point(290, 120);
            lblHash.Name = "lblHash";
            lblHash.Size = new Size(42, 20);
            lblHash.TabIndex = 10;
            lblHash.Text = "Hash";
            // 
            // cmbHash
            // 
            cmbHash.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbHash.FormattingEnabled = true;
            cmbHash.Location = new Point(340, 117);
            cmbHash.Name = "cmbHash";
            cmbHash.Size = new Size(160, 28);
            cmbHash.TabIndex = 11;
            // 
            // lblKey
            // 
            lblKey.AutoSize = true;
            lblKey.Location = new Point(12, 155);
            lblKey.Name = "lblKey";
            lblKey.Size = new Size(88, 20);
            lblKey.TabIndex = 12;
            lblKey.Text = "Key (phrase)";
            // 
            // txtKey
            // 
            txtKey.Location = new Point(110, 152);
            txtKey.Name = "txtKey";
            txtKey.PasswordChar = '*';
            txtKey.Size = new Size(390, 27);
            txtKey.TabIndex = 13;
            // 
            // btnEncodeFile
            // 
            btnEncodeFile.Location = new Point(520, 116);
            btnEncodeFile.Name = "btnEncodeFile";
            btnEncodeFile.Size = new Size(130, 25);
            btnEncodeFile.TabIndex = 12;
            btnEncodeFile.Text = "Encode file...";
            btnEncodeFile.UseVisualStyleBackColor = true;
            btnEncodeFile.Click += new System.EventHandler(this.btnEncodeFile_Click);
            // 
            // btnDecodeFile
            // 
            btnDecodeFile.Location = new Point(662, 116);
            btnDecodeFile.Name = "btnDecodeFile";
            btnDecodeFile.Size = new Size(130, 25);
            btnDecodeFile.TabIndex = 13;
            btnDecodeFile.Text = "Decode file...";
            btnDecodeFile.UseVisualStyleBackColor = true;
            btnDecodeFile.Click += new System.EventHandler(this.btnDecodeFile_Click);
            // 
            // grpTcp
            // 
            grpTcp.Controls.Add(btnSend);
            grpTcp.Controls.Add(btnListen);
            grpTcp.Controls.Add(nudDestPort);
            grpTcp.Controls.Add(lblDestPort);
            grpTcp.Controls.Add(nudPort);
            grpTcp.Controls.Add(lblPort);
            grpTcp.Controls.Add(txtHost);
            grpTcp.Controls.Add(lblHost);
            grpTcp.Location = new Point(12, 190);
            grpTcp.Name = "grpTcp";
            grpTcp.Size = new Size(780, 60);
            grpTcp.TabIndex = 14;
            grpTcp.TabStop = false;
            grpTcp.Text = "TCP transfer";
            // 
            // btnSend
            // 
            btnSend.Location = new Point(640, 21);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(130, 25);
            btnSend.TabIndex = 9;
            btnSend.Text = "Encode + Send...";
            btnSend.UseVisualStyleBackColor = true;
            btnSend.Click += new System.EventHandler(this.btnEncodeSend_Click);
            //
            // btnListen
            // 
            btnListen.Location = new Point(550, 21);
            btnListen.Name = "btnListen";
            btnListen.Size = new Size(80, 25);
            btnListen.TabIndex = 8;
            btnListen.Text = "Listen";
            btnListen.UseVisualStyleBackColor = true;
            btnListen.Click += new System.EventHandler(this.btnListen_Click);
            // 
            // nudPort
            // 
            nudPort.Location = new Point(280, 23);
            nudPort.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            nudPort.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            nudPort.Name = "nudPort";
            nudPort.Size = new Size(90, 27);
            nudPort.TabIndex = 3;
            nudPort.Value = new decimal(new int[] { 9000, 0, 0, 0 });
            // 
            // lblPort
            // 
            lblPort.AutoSize = true;
            lblPort.Location = new Point(235, 26);
            lblPort.Name = "lblPort";
            lblPort.Size = new Size(40, 20);
            lblPort.TabIndex = 2;
            lblPort.Text = "Listen";
            // 
            // nudDestPort
            // 
            nudDestPort.Location = new Point(450, 23);
            nudDestPort.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            nudDestPort.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            nudDestPort.Name = "nudDestPort";
            nudDestPort.Size = new Size(90, 27);
            nudDestPort.TabIndex = 7;
            nudDestPort.Value = new decimal(new int[] { 9001, 0, 0, 0 });
            // 
            // lblDestPort
            // 
            lblDestPort.AutoSize = true;
            lblDestPort.Location = new Point(380, 26);
            lblDestPort.Name = "lblDestPort";
            lblDestPort.Size = new Size(65, 20);
            lblDestPort.TabIndex = 6;
            lblDestPort.Text = "Dest Port";
            // 
            // txtHost
            // 
            txtHost.Location = new Point(48, 23);
            txtHost.Name = "txtHost";
            txtHost.Size = new Size(180, 27);
            txtHost.TabIndex = 1;
            // 
            // lblHost
            // 
            lblHost.AutoSize = true;
            lblHost.Location = new Point(10, 26);
            lblHost.Name = "lblHost";
            lblHost.Size = new Size(40, 20);
            lblHost.TabIndex = 0;
            lblHost.Text = "Host";
            // 
            // txtLog
            // 
            txtLog.Location = new Point(12, 260);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(780, 175);
            txtLog.TabIndex = 15;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(804, 450);
            Controls.Add(txtLog);
            Controls.Add(grpTcp);
            Controls.Add(btnDecodeFile);
            Controls.Add(btnEncodeFile);
            Controls.Add(txtKey);
            Controls.Add(lblKey);
            Controls.Add(cmbHash);
            Controls.Add(lblHash);
            Controls.Add(cmbCipher);
            Controls.Add(lblCipher);
            Controls.Add(txtReceivedDir);
            Controls.Add(lblReceived);
            Controls.Add(txtEncodedDir);
            Controls.Add(lblEncoded);
            Controls.Add(btnToggleFsw);
            Controls.Add(btnBrowseTarget);
            Controls.Add(txtTargetDir);
            Controls.Add(lblTarget);
            Name = "Form1";
            Text = "ProjekatZastita";
            grpTcp.ResumeLayout(false);
            grpTcp.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudPort).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.TextBox txtTargetDir;
        private System.Windows.Forms.Button btnBrowseTarget;
        private System.Windows.Forms.Button btnToggleFsw;
        private System.Windows.Forms.Label lblEncoded;
        private System.Windows.Forms.TextBox txtEncodedDir;
        private System.Windows.Forms.Label lblReceived;
        private System.Windows.Forms.TextBox txtReceivedDir;
        private System.Windows.Forms.Label lblCipher;
        private System.Windows.Forms.ComboBox cmbCipher;
        private System.Windows.Forms.Label lblHash;
        private System.Windows.Forms.ComboBox cmbHash;
        private System.Windows.Forms.Label lblKey;
        private System.Windows.Forms.TextBox txtKey;
        private System.Windows.Forms.Button btnEncodeFile;
        private System.Windows.Forms.Button btnDecodeFile;
        private System.Windows.Forms.Button btnInspectHeader;
        private System.Windows.Forms.GroupBox grpTcp;
        private System.Windows.Forms.Label lblHost;
        private System.Windows.Forms.TextBox txtHost;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.NumericUpDown nudPort;
        private System.Windows.Forms.Label lblDestPort;
        private System.Windows.Forms.NumericUpDown nudDestPort;
        private System.Windows.Forms.Button btnListen;
        private System.Windows.Forms.Button btnSend;
        private System.Windows.Forms.Button btnEncodeSend;
        private System.Windows.Forms.TextBox txtLog;
    }
}
