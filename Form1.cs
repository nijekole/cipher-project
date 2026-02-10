namespace ProjekatZastita
{
    public partial class Form1 : Form
    {
        private readonly Models.AppSettings _settings;
        private readonly Services.Logger _logger;
        private readonly Services.FileHeaderService _headerService;
        private readonly Services.CryptoPipeline _crypto;
        private readonly Services.FswService _fsw;
        private readonly Services.TcpFileTransferService _tcp;

        public Form1()
        {
            InitializeComponent();

            _settings = Models.AppSettings.CreateDefault(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ProjekatZastita"));

            _logger = new Services.Logger(Path.Combine(_settings.EncodedDirectory, "logs", "app.log"));
            _headerService = new Services.FileHeaderService();
            _crypto = new Services.CryptoPipeline(_headerService);
            _fsw = new Services.FswService();

            _tcp = new Services.TcpFileTransferService("DefaultKeyPlaceholder");

            txtTargetDir.Text = _settings.TargetDirectory;
            txtEncodedDir.Text = _settings.EncodedDirectory;
            txtReceivedDir.Text = _settings.ReceivedDirectory;
            txtHost.Text = _settings.TcpHost;
            nudPort.Value = _settings.TcpPort;

            cmbCipher.Items.AddRange(["LEA-128", "LEA-128-PCBC", "Foursquare"]);
            cmbCipher.SelectedIndex = 1; 
            cmbHash.Items.AddRange(["SHA-256"]);
            cmbHash.SelectedIndex = 0;

            _logger.LineLogged += line =>
            {
                if (IsDisposed) return;
                BeginInvoke(() =>
                {
                    txtLog.AppendText(line + Environment.NewLine);
                });
            };

            _fsw.FileDetected += async fullPath =>
            {
                _logger.Info($"FSW DETECTED: {fullPath}");
                try
                {
                    await Services.FswService.WaitForFileReadyAsync(fullPath, TimeSpan.FromSeconds(30));
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "FSW file not ready");
                    return;
                }
                BeginInvoke(() => MessageBox.Show(this, $"Otkriven fajl: {Path.GetFileName(fullPath)}", "FSW"));
                try
                {
                    var info = await _crypto.EncodeFileAsync(
                        fullPath,
                        _settings.EncodedDirectory,
                        cmbCipher.Text,
                        cmbHash.Text,
                        txtKey.Text);

                    _logger.Info($"ENCODE OK: {info.EncodedFilePath}");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "ENCODE FAIL (FSW)");
                }
            };

            _tcp.Status += msg => _logger.Info(msg);

            _tcp.FileReceivedWithHash += async (path, expectedHash) =>
            {
                try
                {
                    _logger.Info($"TCP file saved: {path}");
                    if (Path.GetExtension(path).Equals(".pze", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.Info("AUTO-DECODE is handled via ACK pipeline (BuildAck)");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Auto-decode after receive failed");
                }
            };
        }

        private async void btnInspectHeader_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Encoded files (*.pze)|*.pze|All files (*.*)|*.*";
            ofd.InitialDirectory = txtEncodedDir.Text;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var (header, payload) = await _headerService.OpenAndReadHeaderAsync(ofd.FileName);
                await using (payload)
                {
                    var json = header.ToJson();
                    _logger.Info($"HEADER READ: {Path.GetFileName(ofd.FileName)}");
                    MessageBox.Show(this, json, "Metadata header", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "HEADER READ FAIL");
                MessageBox.Show(this, ex.Message, "Header error");
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _fsw.Dispose();
            _tcp.Dispose();
            _logger.Dispose();
            base.OnFormClosed(e);
        }

        private void btnBrowseTarget_Click(object sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog();
            dlg.SelectedPath = txtTargetDir.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtTargetDir.Text = dlg.SelectedPath;
                _settings.TargetDirectory = dlg.SelectedPath;
                _logger.Info($"Target directory set: {dlg.SelectedPath}");
            }
        }

        private void btnToggleFsw_Click(object sender, EventArgs e)
        {
            if (_fsw.IsRunning)
            {
                _fsw.Stop();
                btnToggleFsw.Text = "Start FSW";
                _logger.Info("FSW stopped");
                return;
            }

            _fsw.Start(txtTargetDir.Text);
            btnToggleFsw.Text = "Stop FSW";
            _logger.Info("FSW started");
        }

        private async void btnEncodeFile_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.InitialDirectory = txtTargetDir.Text;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _logger.Info($"ENCODE START: {ofd.FileName}");

                var originalSize = new FileInfo(ofd.FileName).Length;
                var originalHash = await Services.CryptoPipeline.ComputeSha256Async(ofd.FileName);
                var originalHashHex = Convert.ToHexString(originalHash).ToLowerInvariant();

                _logger.Info($"Original size: {originalSize} bytes");
                _logger.Info($"Original hash: {originalHashHex}");

                var info = await _crypto.EncodeFileAsync(
                    ofd.FileName,
                    txtEncodedDir.Text,
                    cmbCipher.Text,
                    cmbHash.Text,
                    txtKey.Text);

                _logger.Info($"ENCODE OK: {info.EncodedFilePath}");
                _logger.Info($"Header stored hash: {info.Header.FileHash}");

                if (originalHashHex != info.Header.FileHash)
                {
                    _logger.Error(null, "WARNING: Hash mismatch between computed and stored!");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "ENCODE FAIL");
                MessageBox.Show(this, ex.Message, "Encode error");
            }
        }

        private async void btnDecodeFile_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Encoded files (*.pze)|*.pze|All files (*.*)|*.*";
            ofd.InitialDirectory = txtEncodedDir.Text;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                if (string.IsNullOrWhiteSpace(txtKey.Text))
                    throw new InvalidOperationException("Key (phrase) is required.");

                // Verify file has proper header
                var (header, payload) = await _headerService.OpenAndReadHeaderAsync(ofd.FileName);
                await using (payload)
                {
                    if (string.IsNullOrWhiteSpace(header.EncryptionAlgorithm))
                        throw new InvalidOperationException("Missing encryptionAlgorithm in file header.");

                    _logger.Info($"Header: Algorithm={header.EncryptionAlgorithm}, OriginalSize={header.FileSizeBytes}, Hash={header.FileHash}");
                }

                _logger.Info($"DECODE START: {ofd.FileName}");
                var outPath = await _crypto.DecodeFileAsync(ofd.FileName, txtReceivedDir.Text, txtKey.Text);

                // Verify hash after decoding
                var decodedHash = await Services.CryptoPipeline.ComputeSha256Async(outPath);
                var decodedHashHex = Convert.ToHexString(decodedHash).ToLowerInvariant();

                _logger.Info($"DECODE OK: {outPath}");
                _logger.Info($"Decoded file hash: {decodedHashHex}");

                MessageBox.Show(this, $"Dekodirano u: {outPath}\n\nHash: {decodedHashHex.Substring(0, 16)}...", "Decode");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "DECODE FAIL");
                MessageBox.Show(this, ex.Message, "Decode error");
            }
        }

        private async void btnListen_Click(object sender, EventArgs e)
        {
            try
            {
                if (_tcp.IsListening)
                {
                    _tcp.StopListening();
                    btnListen.Text = "Listen";
                    _logger.Info("TCP LISTEN STOP");
                    return;
                }

                // Validate and set shared key before listening
                if (string.IsNullOrWhiteSpace(txtKey.Text))
                {
                    MessageBox.Show(this, "Shared key is required for TCP communication!", "Key Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _tcp.SetSharedKey(txtKey.Text);
                await _tcp.StartListeningAsync((int)nudPort.Value, txtReceivedDir.Text);
                btnListen.Text = "Stop";
                _logger.Info($"TCP LISTEN START: {(int)nudPort.Value} with key: {txtKey.Text.Substring(0, Math.Min(4, txtKey.Text.Length))}***");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Start listen failed");
                MessageBox.Show(this, ex.Message, "TCP error");
            }
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Encoded files (*.pze)|*.pze|All files (*.*)|*.*";
            ofd.InitialDirectory = txtEncodedDir.Text;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                await _tcp.SendFileAsync(txtHost.Text, (int)nudDestPort.Value, ofd.FileName);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Send failed");
                MessageBox.Show(this, ex.Message, "TCP error");
            }
        }

        private async void btnEncodeSend_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.InitialDirectory = txtTargetDir.Text;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                // Validate shared key
                if (string.IsNullOrWhiteSpace(txtKey.Text))
                {
                    MessageBox.Show(this, "Shared key is required for encryption and TCP!", "Key Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _logger.Info($"ENCODE+SEND START: {ofd.FileName}");

                var info = await _crypto.EncodeFileAsync(
                    ofd.FileName,
                    txtEncodedDir.Text,
                    cmbCipher.Text,
                    cmbHash.Text,
                    txtKey.Text);

                _logger.Info($"ENCODE OK: {info.EncodedFilePath}");

                // Set shared key for TCP communication
                _tcp.SetSharedKey(txtKey.Text);

                _logger.Info($"TCP SEND TARGET: {txtHost.Text}:{(int)nudDestPort.Value}");

                var expectedPlainHash = await Services.CryptoPipeline.ComputeSha256Async(ofd.FileName);
                await _tcp.SendFileAsync(txtHost.Text, (int)nudDestPort.Value, info.EncodedFilePath, expectedPlainHash);
                _logger.Info($"SEND OK: {Path.GetFileName(info.EncodedFilePath)}");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "ENCODE+SEND FAIL");
                MessageBox.Show(this, ex.Message, "Encode+Send error");
            }
        }
    }
}
