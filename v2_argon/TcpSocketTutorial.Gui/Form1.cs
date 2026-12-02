using System.Net;
using TcpSocketTutorial.Core;

namespace TcpSocketTutorial.Gui;

public partial class Form1 : Form
{
    private readonly TutorialTcpServer _server = new();
    private readonly TutorialTcpClient _client = new();

    // Server Controls
    private TextBox _txtServerIp = null!;
    private NumericUpDown _numServerPort = null!;
    private Button _btnServerToggle = null!;
    private CheckBox _chkServerFraming = null!;
    private CheckBox _chkAutoEcho = null!;
    private ListBox _lstClients = null!;
    private TextBox _txtServerSend = null!;
    private Button _btnServerSendSelected = null!;
    private Button _btnServerBroadcast = null!;
    private TextBox _txtServerLog = null!;
    private Label _lblServerStatus = null!;

    // Client Controls
    private TextBox _txtClientHost = null!;
    private NumericUpDown _numClientPort = null!;
    private Button _btnClientToggle = null!;
    private CheckBox _chkClientFraming = null!;
    private TextBox _txtClientSend = null!;
    private Button _btnClientSend = null!;
    private Button _btnBurstTest = null!;
    private Button _btnRawSocketDemo = null!;
    private TextBox _txtClientLog = null!;
    private Label _lblClientStatus = null!;

    // Packet Inspector Controls
    private DataGridView _gridPackets = null!;
    private Button _btnClearLogs = null!;

    public Form1()
    {
        InitializeComponent();
        BuildTutorialDashboardUi();
        BindEvents();
    }

    private void BuildTutorialDashboardUi()
    {
        Text = "C# TCP/IP 소켓 통신 올인원 튜토리얼 (Server + Client + Packet Hex Inspector)";
        Size = new Size(1280, 860);
        MinimumSize = new Size(1050, 740);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Malgun Gothic", 9.5f, FontStyle.Regular);
        BackColor = Color.FromArgb(245, 247, 250);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(10)
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));   // 상단 배너 및 퀵 가이드
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 62f));    // 중단 좌(Server) / 우(Client)
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 38f));    // 하단 패킷 분석기 & 튜토리얼 액션

        // 1. 상단 헤더 패널
        var headerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(30, 41, 59),
            Padding = new Padding(14, 8, 14, 8)
        };

        var lblTitle = new Label
        {
            Text = "TCP/IP Socket 통신 실습 튜토리얼 워크벤치",
            ForeColor = Color.White,
            Font = new Font("Malgun Gothic", 13f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(14, 8)
        };

        var lblSubtitle = new Label
        {
            Text = "Step 1: Raw Socket API  |  Step 2: Async Server/Client  |  Step 3: 멀티 클라이언트 Broadcast  |  Step 4: 4-Byte Length-Prefixed Framing & Hex 분석",
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Malgun Gothic", 9f, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(16, 34)
        };

        _btnRawSocketDemo = new Button
        {
            Text = "Step 1: Raw Socket 라이프사이클 자동 시연",
            BackColor = Color.FromArgb(14, 165, 233),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            Size = new Size(290, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerPanel.Width - 305, 11),
            Cursor = Cursors.Hand
        };
        _btnRawSocketDemo.FlatAppearance.BorderSize = 0;

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Controls.Add(_btnRawSocketDemo);
        mainLayout.Controls.Add(headerPanel, 0, 0);

        // 2. 중단 좌/우 분할 (Server / Client)
        var middleSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 1,
            ColumnCount = 2,
            Margin = new Padding(0, 6, 0, 6)
        };
        middleSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        middleSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        middleSplit.Controls.Add(CreateServerGroup(), 0, 0);
        middleSplit.Controls.Add(CreateClientGroup(), 1, 0);
        mainLayout.Controls.Add(middleSplit, 0, 1);

        // 3. 하단 실시간 패킷 Hex 인스펙터
        mainLayout.Controls.Add(CreatePacketInspectorGroup(), 0, 2);

        Controls.Add(mainLayout);
    }

    private GroupBox CreateServerGroup()
    {
        var group = new GroupBox
        {
            Text = " [1] TCP Server (TcpListener - 비동기 멀티 클라이언트) ",
            Dock = DockStyle.Fill,
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Bold),
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 6, 0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 5,
            ColumnCount = 1,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Regular)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f)); // 설정 바
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f)); // 옵션 바
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 95f)); // 접속 클라이언트 목록
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // 서버 로그
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f)); // 서버 전송 바

        // Row 0: IP / Port / Start 버튼
        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = false };
        topBar.Controls.Add(new Label { Text = "Bind IP:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        _txtServerIp = new TextBox { Text = "127.0.0.1", Width = 95, Margin = new Padding(0, 4, 8, 0) };
        topBar.Controls.Add(_txtServerIp);

        topBar.Controls.Add(new Label { Text = "Port:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        _numServerPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 9000, Width = 70, Margin = new Padding(0, 4, 10, 0) };
        topBar.Controls.Add(_numServerPort);

        _btnServerToggle = new Button
        {
            Text = "서버 시작 (Listen)",
            Width = 135,
            Height = 29,
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnServerToggle.FlatAppearance.BorderSize = 0;
        topBar.Controls.Add(_btnServerToggle);

        _lblServerStatus = new Label
        {
            Text = "● 중지됨",
            ForeColor = Color.FromArgb(185, 28, 28),
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(10, 7, 0, 0)
        };
        topBar.Controls.Add(_lblServerStatus);
        layout.Controls.Add(topBar, 0, 0);

        // Row 1: 옵션 체크박스
        var optBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _chkServerFraming = new CheckBox
        {
            Text = "4바이트 길이 헤더 프레이밍 (Length-Prefix)",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 4, 16, 0)
        };
        _chkAutoEcho = new CheckBox
        {
            Text = "수신 시 자동 Echo 응답",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 0)
        };
        optBar.Controls.Add(_chkServerFraming);
        optBar.Controls.Add(_chkAutoEcho);
        layout.Controls.Add(optBar, 0, 1);

        // Row 2: 연결된 클라이언트 목록
        var clientPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        clientPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
        clientPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        var lblClientList = new Label
        {
            Text = "접속 클라이언트:\r\n(선택하여 1:1 전송)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lstClients = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9.5f)
        };
        clientPanel.Controls.Add(lblClientList, 0, 0);
        clientPanel.Controls.Add(_lstClients, 1, 0);
        layout.Controls.Add(clientPanel, 0, 2);

        // Row 3: 서버 로그
        _txtServerLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = Color.FromArgb(134, 239, 172),
            Font = new Font("Consolas", 9.5f)
        };
        layout.Controls.Add(_txtServerLog, 0, 3);

        // Row 4: 서버 메시지 전송 바
        var sendBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        sendBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        sendBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95f));
        sendBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));

        _txtServerSend = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = "서버에서 보내는 공지 메시지입니다!",
            Margin = new Padding(0, 4, 6, 0)
        };
        _btnServerSendSelected = new Button
        {
            Text = "선택 전송",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 6, 2)
        };
        _btnServerBroadcast = new Button
        {
            Text = "전체 브로드캐스트",
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 2, 0, 2)
        };
        _btnServerBroadcast.FlatAppearance.BorderSize = 0;

        sendBar.Controls.Add(_txtServerSend, 0, 0);
        sendBar.Controls.Add(_btnServerSendSelected, 1, 0);
        sendBar.Controls.Add(_btnServerBroadcast, 2, 0);
        layout.Controls.Add(sendBar, 0, 4);

        group.Controls.Add(layout);
        return group;
    }

    private GroupBox CreateClientGroup()
    {
        var group = new GroupBox
        {
            Text = " [2] TCP Client (TcpClient / NetworkStream - 비동기 송수신) ",
            Dock = DockStyle.Fill,
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Bold),
            Padding = new Padding(10),
            Margin = new Padding(6, 0, 0, 0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 5,
            ColumnCount = 1,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Regular)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f)); // 연결 바
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f)); // 옵션 바
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 95f)); // 튜토리얼 실험 가이드 박스
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // 클라이언트 로그
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f)); // 클라이언트 전송 바

        // Row 0: Host / Port / Connect 버튼
        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        topBar.Controls.Add(new Label { Text = "Server IP:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        _txtClientHost = new TextBox { Text = "127.0.0.1", Width = 95, Margin = new Padding(0, 4, 8, 0) };
        topBar.Controls.Add(_txtClientHost);

        topBar.Controls.Add(new Label { Text = "Port:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        _numClientPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 9000, Width = 70, Margin = new Padding(0, 4, 10, 0) };
        topBar.Controls.Add(_numClientPort);

        _btnClientToggle = new Button
        {
            Text = "서버 접속 (Connect)",
            Width = 145,
            Height = 29,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnClientToggle.FlatAppearance.BorderSize = 0;
        topBar.Controls.Add(_btnClientToggle);

        _lblClientStatus = new Label
        {
            Text = "● 미연결",
            ForeColor = Color.FromArgb(185, 28, 28),
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(10, 7, 0, 0)
        };
        topBar.Controls.Add(_lblClientStatus);
        layout.Controls.Add(topBar, 0, 0);

        // Row 1: 프레이밍 옵션 및 연속 패킷 테스트 버튼
        var optBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _chkClientFraming = new CheckBox
        {
            Text = "4바이트 길이 헤더 프레이밍 (서버 설정과 동기화됨)",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 4, 12, 0)
        };
        _btnBurstTest = new Button
        {
            Text = "연속 5개 패킷 고속 전송 실험 (Sticky Packet 확인)",
            AutoSize = true,
            Height = 26,
            BackColor = Color.FromArgb(245, 158, 11),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Malgun Gothic", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnBurstTest.FlatAppearance.BorderSize = 0;
        optBar.Controls.Add(_chkClientFraming);
        optBar.Controls.Add(_btnBurstTest);
        layout.Controls.Add(optBar, 0, 1);

        // Row 2: 튜토리얼 핵심 개념 설명 카드
        var tipBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.FromArgb(254, 249, 195),
            ForeColor = Color.FromArgb(113, 63, 18),
            BorderStyle = BorderStyle.FixedSingle,
            Text =
                "[실습 가이드]\r\n" +
                "1) 좌측 [서버 시작] 클릭 -> 우측 [서버 접속] 클릭 -> 메시지 전송 후 하단 Hex 패킷 구조를 확인하세요.\r\n" +
                "2) [연속 5개 패킷 고속 전송 실험] 버튼을 눌러보세요:\r\n" +
                "   - 프레이밍 ON일 때: 앞 4바이트(00 00 00 XX) 길이 헤더 덕분에 5개 메시지가 정확히 분리됩니다.\r\n" +
                "   - 프레이밍 OFF일 때: TCP 스트림 특성상 여러 메시지가 하나로 합쳐져(Sticky Packet) 수신될 수 있습니다."
        };
        layout.Controls.Add(tipBox, 0, 2);

        // Row 3: 클라이언트 로그
        _txtClientLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = Color.FromArgb(125, 211, 252),
            Font = new Font("Consolas", 9.5f)
        };
        layout.Controls.Add(_txtClientLog, 0, 3);

        // Row 4: 클라이언트 메시지 전송 바
        var sendBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        sendBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        sendBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115f));

        _txtClientSend = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = "Hello TCP/IP! 안녕하세요 소켓 튜토리얼!",
            Margin = new Padding(0, 4, 6, 0)
        };
        _btnClientSend = new Button
        {
            Text = "서버로 전송 (Send)",
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Bold),
            Margin = new Padding(0, 2, 0, 2)
        };
        _btnClientSend.FlatAppearance.BorderSize = 0;

        sendBar.Controls.Add(_txtClientSend, 0, 0);
        sendBar.Controls.Add(_btnClientSend, 1, 0);
        layout.Controls.Add(sendBar, 0, 4);

        group.Controls.Add(layout);
        return group;
    }

    private GroupBox CreatePacketInspectorGroup()
    {
        var group = new GroupBox
        {
            Text = " [3] 실시간 패킷 와이어 인스펙터 (Wire Packet Hex & Length-Prefix 분석기) ",
            Dock = DockStyle.Fill,
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Bold),
            Padding = new Padding(10)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Font = new Font("Malgun Gothic", 9f, FontStyle.Regular)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        topBar.Controls.Add(new Label
        {
            Text = "네트워크 스트림에 실제로 기록된 바이트(UTF-8 + Big-Endian 4B 길이 헤더)를 실시간으로 분석합니다.",
            AutoSize = true,
            Margin = new Padding(0, 5, 20, 0)
        });
        _btnClearLogs = new Button
        {
            Text = "로그 및 패킷 목록 지우기",
            AutoSize = true,
            Height = 25
        };
        topBar.Controls.Add(_btnClearLogs);
        layout.Controls.Add(topBar, 0, 0);

        _gridPackets = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            Font = new Font("Consolas", 9f)
        };

        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "시간", FillWeight = 11 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "구분", FillWeight = 11 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "대상 EndPoint", FillWeight = 14 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "프레이밍", FillWeight = 11 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "크기", FillWeight = 8 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "디코딩 메시지", FillWeight = 22 });
        _gridPackets.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Raw Bytes (Hex | ASCII)", FillWeight = 35 });

        layout.Controls.Add(_gridPackets, 0, 1);
        group.Controls.Add(layout);
        return group;
    }

    private void BindEvents()
    {
        // Server Events
        _server.OnLog += msg => AppendLogSafe(_txtServerLog, msg);
        _server.OnClientListChanged += clients => InvokeUI(() =>
        {
            string? prevSelected = _lstClients.SelectedItem as string;
            _lstClients.Items.Clear();
            foreach (var c in clients)
                _lstClients.Items.Add(c);
            if (prevSelected != null && _lstClients.Items.Contains(prevSelected))
                _lstClients.SelectedItem = prevSelected;
            else if (_lstClients.Items.Count > 0)
                _lstClients.SelectedIndex = 0;
        });
        _server.OnPacketTransferred += pkt => AddPacketRowSafe("Server " + pkt.Direction, pkt);

        // Client Events
        _client.OnLog += msg => AppendLogSafe(_txtClientLog, msg);
        _client.OnConnectionStateChanged += connected => InvokeUI(() =>
        {
            _btnClientToggle.Text = connected ? "연결 종료 (Disconnect)" : "서버 접속 (Connect)";
            _btnClientToggle.BackColor = connected ? Color.FromArgb(220, 38, 38) : Color.FromArgb(37, 99, 235);
            _lblClientStatus.Text = connected ? $"● 연결됨 ({_client.LocalEndPoint})" : "● 미연결";
            _lblClientStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(185, 28, 28);
        });
        _client.OnPacketTransferred += pkt => AddPacketRowSafe("Client " + pkt.Direction, pkt);

        // Framing Checkbox 동기화 (서버와 클라이언트가 동일한 프로토콜을 사용하도록 동기화)
        _chkServerFraming.CheckedChanged += (_, _) =>
        {
            bool framed = _chkServerFraming.Checked;
            _server.UseLengthPrefixFraming = framed;
            _client.UseLengthPrefixFraming = framed;
            if (_chkClientFraming.Checked != framed)
                _chkClientFraming.Checked = framed;
        };
        _chkClientFraming.CheckedChanged += (_, _) =>
        {
            bool framed = _chkClientFraming.Checked;
            _client.UseLengthPrefixFraming = framed;
            _server.UseLengthPrefixFraming = framed;
            if (_chkServerFraming.Checked != framed)
                _chkServerFraming.Checked = framed;
        };
        _chkAutoEcho.CheckedChanged += (_, _) => _server.AutoEcho = _chkAutoEcho.Checked;

        // Buttons
        _btnServerToggle.Click += async (_, _) => await ToggleServerAsync();
        _btnClientToggle.Click += async (_, _) => await ToggleClientAsync();
        _btnClientSend.Click += async (_, _) => await SendFromClientAsync();
        _txtClientSend.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendFromClientAsync();
            }
        };

        _btnServerSendSelected.Click += async (_, _) =>
        {
            if (_lstClients.SelectedItem is not string clientId)
            {
                MessageBox.Show("전송할 클라이언트를 목록에서 선택하세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!string.IsNullOrWhiteSpace(_txtServerSend.Text))
                await _server.SendToClientAsync(clientId, _txtServerSend.Text);
        };

        _btnServerBroadcast.Click += async (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_txtServerSend.Text))
                await _server.BroadcastAsync(_txtServerSend.Text);
        };

        _btnBurstTest.Click += async (_, _) => await RunBurstFramingExperimentAsync();
        _btnRawSocketDemo.Click += async (_, _) => await RunRawSocketDemoOnUiAsync();

        _btnClearLogs.Click += (_, _) =>
        {
            _txtServerLog.Clear();
            _txtClientLog.Clear();
            _gridPackets.Rows.Clear();
        };

        FormClosing += async (_, _) =>
        {
            await _client.DisposeAsync();
            await _server.DisposeAsync();
        };
    }

    private async Task ToggleServerAsync()
    {
        try
        {
            if (!_server.IsRunning)
            {
                IPAddress ip = IPAddress.Parse(_txtServerIp.Text.Trim());
                int port = (int)_numServerPort.Value;
                _server.Start(ip, port);

                _btnServerToggle.Text = "서버 중지 (Stop)";
                _btnServerToggle.BackColor = Color.FromArgb(220, 38, 38);
                _lblServerStatus.Text = $"● 리스닝 ({ip}:{port})";
                _lblServerStatus.ForeColor = Color.FromArgb(22, 163, 74);
            }
            else
            {
                await _server.StopAsync();
                _btnServerToggle.Text = "서버 시작 (Listen)";
                _btnServerToggle.BackColor = Color.FromArgb(22, 163, 74);
                _lblServerStatus.Text = "● 중지됨";
                _lblServerStatus.ForeColor = Color.FromArgb(185, 28, 28);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"서버 시작/중지 오류: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ToggleClientAsync()
    {
        try
        {
            if (!_client.IsConnected)
            {
                string host = _txtClientHost.Text.Trim();
                int port = (int)_numClientPort.Value;
                await _client.ConnectAsync(host, port);
            }
            else
            {
                await _client.DisconnectAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"클라이언트 연결 오류: {ex.Message}\r\n먼저 좌측 [서버 시작] 버튼을 눌렀는지 확인하세요.", "연결 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SendFromClientAsync()
    {
        if (!_client.IsConnected)
        {
            MessageBox.Show("먼저 서버에 접속(Connect)하세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string msg = _txtClientSend.Text;
        if (string.IsNullOrEmpty(msg)) return;

        try
        {
            await _client.SendAsync(msg);
        }
        catch (Exception ex)
        {
            AppendLogSafe(_txtClientLog, $"[전송 오류] {ex.Message}");
        }
    }

    private async Task RunBurstFramingExperimentAsync()
    {
        try
        {
            // 서버와 클라이언트가 켜져 있지 않으면 자동으로 시작 및 연결
            if (!_server.IsRunning)
                await ToggleServerAsync();
            if (!_client.IsConnected)
                await ToggleClientAsync();

            AppendLogSafe(_txtClientLog, $"--- [연속 5개 패킷 고속 전송 실험 시작 (Framing={(_client.UseLengthPrefixFraming ? "ON" : "OFF")})] ---");
            for (int i = 1; i <= 5; i++)
            {
                await _client.SendAsync($"BurstPacket #{i}");
            }
        }
        catch (Exception ex)
        {
            AppendLogSafe(_txtClientLog, $"[실험 오류] {ex.Message}");
        }
    }

    private async Task RunRawSocketDemoOnUiAsync()
    {
        _btnRawSocketDemo.Enabled = false;
        try
        {
            int demoPort = (int)_numServerPort.Value + 1;
            await RawSocketDemo.RunEchoDemoAsync(demoPort, msg =>
            {
                AppendLogSafe(_txtServerLog, msg);
                AppendLogSafe(_txtClientLog, msg);
            });
        }
        catch (Exception ex)
        {
            AppendLogSafe(_txtServerLog, $"[Raw Socket 데모 오류] {ex.Message}");
        }
        finally
        {
            _btnRawSocketDemo.Enabled = true;
        }
    }

    private void AppendLogSafe(TextBox box, string message)
    {
        InvokeUI(() =>
        {
            box.AppendText(message + Environment.NewLine);
        });
    }

    private void AddPacketRowSafe(string actorDirection, SocketPacketEventArgs pkt)
    {
        InvokeUI(() =>
        {
            int rowIndex = _gridPackets.Rows.Add(
                DateTime.Now.ToString("HH:mm:ss.fff"),
                actorDirection,
                pkt.RemoteEndPoint,
                pkt.IsFramed ? "4B Length-Prefix" : "Raw Stream",
                $"{pkt.RawBytes.Length} B",
                pkt.Message,
                PacketFraming.ToHexViewerString(pkt.RawBytes)
            );
            _gridPackets.FirstDisplayedScrollingRowIndex = rowIndex;
        });
    }

    private void InvokeUI(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
            BeginInvoke(action);
        else
            action();
    }
}
