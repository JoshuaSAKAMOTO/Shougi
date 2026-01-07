namespace Shougi
{
    public partial class Form1 : Form
    {
        private readonly ShogiBoard _board = new();
        private const int CellSize = 60;
        private const int BoardOffsetX = 120;
        private const int BoardOffsetY = 50;

        // 選択中の駒の位置
        private int _selectedX = -1;
        private int _selectedY = -1;

        // 選択中の持ち駒
        private Piece? _selectedHandPiece = null;

        // 移動可能なマス
        private List<(int x, int y)> _validMoves = new();

        // CPU対戦用
        private UsiEngine? _engine;
        private bool _isCpuMode = false;
        private Player _cpuPlayer = Player.Gote;
        private bool _isThinking = false;

        // UIコントロール
        private Button? _btnCpuMode;
        private Button? _btnNewGame;
        private Label? _lblStatus;

        public Form1()
        {
            InitializeComponent();

            this.Text = "将棋";
            this.ClientSize = new Size(850, 700);
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(240, 217, 181);

            this.Paint += Form1_Paint;
            this.MouseClick += Form1_MouseClick;
            this.FormClosing += Form1_FormClosing;

            InitializeControls();
        }

        private void InitializeControls()
        {
            // CPU対戦ボタン
            _btnCpuMode = new Button
            {
                Text = "CPU対戦",
                Location = new Point(BoardOffsetX + CellSize * 9 + 20, BoardOffsetY + CellSize * 5 + 20),
                Size = new Size(100, 30)
            };
            _btnCpuMode.Click += BtnCpuMode_Click;
            this.Controls.Add(_btnCpuMode);

            // 新規対局ボタン
            _btnNewGame = new Button
            {
                Text = "新規対局",
                Location = new Point(BoardOffsetX + CellSize * 9 + 20, BoardOffsetY + CellSize * 5 + 60),
                Size = new Size(100, 30)
            };
            _btnNewGame.Click += BtnNewGame_Click;
            this.Controls.Add(_btnNewGame);

            // ステータスラベル
            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(BoardOffsetX + CellSize * 9 + 20, BoardOffsetY + CellSize * 5 + 100),
                Size = new Size(120, 40),
                ForeColor = Color.DarkBlue
            };
            this.Controls.Add(_lblStatus);
        }

        private async void BtnCpuMode_Click(object? sender, EventArgs e)
        {
            if (_isCpuMode)
            {
                // CPUモードを終了
                _isCpuMode = false;
                _engine?.Dispose();
                _engine = null;
                _btnCpuMode!.Text = "CPU対戦";
                _lblStatus!.Text = "";
                return;
            }

            // エンジンファイルを選択
            using var dialog = new OpenFileDialog
            {
                Title = "将棋エンジンを選択",
                Filter = "実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            _lblStatus!.Text = "エンジン起動中...";
            Application.DoEvents();

            _engine = new UsiEngine(dialog.FileName);
            _engine.BestMoveReceived += Engine_BestMoveReceived;

            if (await _engine.StartAsync())
            {
                _isCpuMode = true;
                _btnCpuMode!.Text = "CPU終了";
                _lblStatus.Text = "CPU: 後手";

                // CPUに先手を持たせるか確認
                var result = MessageBox.Show("CPUに先手を持たせますか？", "確認",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    _cpuPlayer = Player.Sente;
                    _lblStatus.Text = "CPU: 先手";
                    // 新規対局開始
                    _board.InitializeBoard();
                    Invalidate();
                    await StartCpuThinkingAsync();
                }
                else
                {
                    _cpuPlayer = Player.Gote;
                }
            }
            else
            {
                MessageBox.Show("エンジンの起動に失敗しました。", "エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                _engine.Dispose();
                _engine = null;
                _lblStatus.Text = "";
            }
        }

        private void BtnNewGame_Click(object? sender, EventArgs e)
        {
            _board.InitializeBoard();
            ClearSelection();
            Invalidate();

            if (_isCpuMode && _cpuPlayer == Player.Sente)
            {
                _ = StartCpuThinkingAsync();
            }
        }

        private async Task StartCpuThinkingAsync()
        {
            if (_engine == null || !_isCpuMode || _isThinking)
                return;

            _isThinking = true;
            _lblStatus!.Text = "思考中...";

            await _engine.NewGameAsync();
            await _engine.StartThinkingAsync(_board.GetPositionCommand(), 3000);
        }

        private void Engine_BestMoveReceived(string line)
        {
            // UIスレッドで実行
            if (InvokeRequired)
            {
                Invoke(() => Engine_BestMoveReceived(line));
                return;
            }

            _isThinking = false;

            // "bestmove 7g7f ponder 3c3d" のような形式
            var parts = line.Split(' ');
            if (parts.Length >= 2)
            {
                var move = parts[1];

                if (move == "resign")
                {
                    MessageBox.Show("CPUが投了しました。あなたの勝ちです！", "対局終了",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    _lblStatus!.Text = "あなたの勝ち";
                    return;
                }

                // 指し手を適用
                if (_board.ApplyUsiMove(move))
                {
                    // 指し手を履歴に記録
                    RecordMoveFromUsi(move);
                    _lblStatus!.Text = _cpuPlayer == Player.Sente ? "CPU: 先手" : "CPU: 後手";
                    Invalidate();
                }
            }
        }

        private void RecordMoveFromUsi(string usiMove)
        {
            if (usiMove.Length >= 4 && usiMove[1] == '*')
            {
                // 駒打ち
                var pieceChar = char.ToUpper(usiMove[0]);
                var toX = 9 - (usiMove[2] - '0');
                var toY = usiMove[3] - 'a';
                var pieceType = pieceChar switch
                {
                    'R' => PieceType.Rook,
                    'B' => PieceType.Bishop,
                    'G' => PieceType.Gold,
                    'S' => PieceType.Silver,
                    'N' => PieceType.Knight,
                    'L' => PieceType.Lance,
                    'P' => PieceType.Pawn,
                    _ => PieceType.None
                };
                _board.RecordMove(0, 0, toX, toY, false, true, pieceType);
            }
            else if (usiMove.Length >= 4)
            {
                var fromX = 9 - (usiMove[0] - '0');
                var fromY = usiMove[1] - 'a';
                var toX = 9 - (usiMove[2] - '0');
                var toY = usiMove[3] - 'a';
                var promote = usiMove.Length > 4 && usiMove[4] == '+';
                _board.RecordMove(fromX, fromY, toX, toY, promote);
            }
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _engine?.Dispose();
        }

        private void Form1_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            DrawBoard(g);
            DrawPieces(g);
            DrawHandPieces(g);
            DrawCurrentPlayer(g);
        }

        private void DrawBoard(Graphics g)
        {
            using var pen = new Pen(Color.Black, 1);
            using var thickPen = new Pen(Color.Black, 2);
            using var highlightBrush = new SolidBrush(Color.FromArgb(100, 255, 255, 0));
            using var validMoveBrush = new SolidBrush(Color.FromArgb(100, 0, 255, 0));

            // 盤面の外枠
            g.DrawRectangle(thickPen, BoardOffsetX, BoardOffsetY, CellSize * 9, CellSize * 9);

            // マス目を描画
            for (int i = 0; i <= 9; i++)
            {
                g.DrawLine(pen, BoardOffsetX + i * CellSize, BoardOffsetY, BoardOffsetX + i * CellSize, BoardOffsetY + CellSize * 9);
                g.DrawLine(pen, BoardOffsetX, BoardOffsetY + i * CellSize, BoardOffsetX + CellSize * 9, BoardOffsetY + i * CellSize);
            }

            // 選択中のマスをハイライト
            if (_selectedX >= 0 && _selectedY >= 0)
            {
                g.FillRectangle(highlightBrush,
                    BoardOffsetX + _selectedX * CellSize + 1,
                    BoardOffsetY + _selectedY * CellSize + 1,
                    CellSize - 2, CellSize - 2);
            }

            // 移動可能なマスをハイライト
            foreach (var (x, y) in _validMoves)
            {
                g.FillRectangle(validMoveBrush,
                    BoardOffsetX + x * CellSize + 1,
                    BoardOffsetY + y * CellSize + 1,
                    CellSize - 2, CellSize - 2);
            }

            // 段と筋の表示
            using var font = new Font("MS Gothic", 12);
            using var brush = new SolidBrush(Color.Black);

            // 筋（右から左に1-9）
            for (int i = 0; i < 9; i++)
            {
                string num = (9 - i).ToString();
                var size = g.MeasureString(num, font);
                g.DrawString(num, font, brush,
                    BoardOffsetX + i * CellSize + (CellSize - size.Width) / 2,
                    BoardOffsetY - size.Height - 5);
            }

            // 段（上から下に一〜九）
            string[] danNames = { "一", "二", "三", "四", "五", "六", "七", "八", "九" };
            for (int i = 0; i < 9; i++)
            {
                var size = g.MeasureString(danNames[i], font);
                g.DrawString(danNames[i], font, brush,
                    BoardOffsetX + CellSize * 9 + 5,
                    BoardOffsetY + i * CellSize + (CellSize - size.Height) / 2);
            }
        }

        private void DrawPieces(Graphics g)
        {
            using var font = new Font("MS Gothic", 24, FontStyle.Bold);
            using var promotedFont = new Font("MS Gothic", 24, FontStyle.Bold);
            using var senteBrush = new SolidBrush(Color.Black);
            using var goteBrush = new SolidBrush(Color.Black);
            using var promotedBrush = new SolidBrush(Color.DarkRed);

            for (int y = 0; y < 9; y++)
            {
                for (int x = 0; x < 9; x++)
                {
                    var piece = _board.GetPiece(x, y);
                    if (piece == null) continue;

                    string text = piece.GetDisplayName();
                    var brush = piece.IsPromoted() ? promotedBrush : senteBrush;
                    var useFont = font;

                    var size = g.MeasureString(text, useFont);
                    float drawX = BoardOffsetX + x * CellSize + (CellSize - size.Width) / 2;
                    float drawY = BoardOffsetY + y * CellSize + (CellSize - size.Height) / 2;

                    // 後手の駒は180度回転
                    if (piece.Owner == Player.Gote)
                    {
                        g.TranslateTransform(drawX + size.Width / 2, drawY + size.Height / 2);
                        g.RotateTransform(180);
                        g.TranslateTransform(-(drawX + size.Width / 2), -(drawY + size.Height / 2));
                    }

                    g.DrawString(text, useFont, brush, drawX, drawY);

                    if (piece.Owner == Player.Gote)
                    {
                        g.ResetTransform();
                    }
                }
            }
        }

        private void DrawHandPieces(Graphics g)
        {
            using var font = new Font("MS Gothic", 16);
            using var smallFont = new Font("MS Gothic", 12);
            using var brush = new SolidBrush(Color.Black);
            using var highlightBrush = new SolidBrush(Color.FromArgb(100, 255, 255, 0));

            // 後手の持ち駒（上側）
            g.DrawString("後手持駒:", font, brush, 10, 10);
            DrawHandPiecesForPlayer(g, _board.GoteHand, 10, 35, Player.Gote, font, smallFont, brush, highlightBrush);

            // 先手の持ち駒（下側）
            g.DrawString("先手持駒:", font, brush, 10, BoardOffsetY + CellSize * 9 + 20);
            DrawHandPiecesForPlayer(g, _board.SenteHand, 10, BoardOffsetY + CellSize * 9 + 45, Player.Sente, font, smallFont, brush, highlightBrush);
        }

        private void DrawHandPiecesForPlayer(Graphics g, List<Piece> hand, int startX, int startY,
            Player player, Font font, Font smallFont, Brush brush, Brush highlightBrush)
        {
            // 持ち駒を種類ごとにグループ化
            var grouped = hand.GroupBy(p => p.Type)
                              .OrderByDescending(gr => GetPieceOrder(gr.Key))
                              .ToList();

            int offsetX = 0;
            foreach (var group in grouped)
            {
                var piece = group.First();
                string text = piece.GetDisplayName();

                // 選択中の持ち駒をハイライト
                if (_selectedHandPiece != null && _selectedHandPiece.Type == piece.Type &&
                    _selectedHandPiece.Owner == player)
                {
                    g.FillRectangle(highlightBrush, startX + offsetX - 2, startY - 2, 40, 30);
                }

                g.DrawString(text, font, brush, startX + offsetX, startY);

                // 枚数が2枚以上なら数字を表示
                if (group.Count() > 1)
                {
                    g.DrawString(group.Count().ToString(), smallFont, brush, startX + offsetX + 25, startY + 10);
                }

                offsetX += 45;
            }
        }

        private int GetPieceOrder(PieceType type)
        {
            return type switch
            {
                PieceType.Rook => 7,
                PieceType.Bishop => 6,
                PieceType.Gold => 5,
                PieceType.Silver => 4,
                PieceType.Knight => 3,
                PieceType.Lance => 2,
                PieceType.Pawn => 1,
                _ => 0
            };
        }

        private void DrawCurrentPlayer(Graphics g)
        {
            using var font = new Font("MS Gothic", 14, FontStyle.Bold);
            using var brush = new SolidBrush(Color.Black);

            string text = _board.CurrentPlayer == Player.Sente ? "先手の番" : "後手の番";
            g.DrawString(text, font, brush, BoardOffsetX + CellSize * 9 + 30, BoardOffsetY + CellSize * 4);
        }

        private void Form1_MouseClick(object? sender, MouseEventArgs e)
        {
            // CPUの手番中または思考中はクリック無効
            if (_isThinking || (_isCpuMode && _board.CurrentPlayer == _cpuPlayer))
                return;

            // 盤上のクリック判定
            int boardX = (e.X - BoardOffsetX) / CellSize;
            int boardY = (e.Y - BoardOffsetY) / CellSize;

            if (boardX >= 0 && boardX < 9 && boardY >= 0 && boardY < 9 &&
                e.X >= BoardOffsetX && e.Y >= BoardOffsetY)
            {
                HandleBoardClick(boardX, boardY);
                Invalidate();
                return;
            }

            // 持ち駒のクリック判定
            HandleHandPieceClick(e.X, e.Y);
            Invalidate();
        }

        private void HandleBoardClick(int x, int y)
        {
            // 持ち駒を選択中なら打つ
            if (_selectedHandPiece != null)
            {
                var dropPieceType = _selectedHandPiece.Type;
                if (_board.DropPiece(_selectedHandPiece, x, y))
                {
                    _board.RecordMove(0, 0, x, y, false, true, dropPieceType);
                    ClearSelection();
                    CheckAndStartCpuTurn();
                }
                return;
            }

            // 移動可能なマスをクリックした場合
            if (_selectedX >= 0 && _selectedY >= 0 && _validMoves.Any(m => m.x == x && m.y == y))
            {
                bool canPromote = _board.CanPromoteMove(_selectedX, _selectedY, x, y);
                bool mustPromote = _board.MustPromote(_selectedX, _selectedY, x, y);

                bool promote = mustPromote;
                if (canPromote && !mustPromote)
                {
                    var result = MessageBox.Show("成りますか？", "成り確認",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    promote = result == DialogResult.Yes;
                }

                int fromX = _selectedX, fromY = _selectedY;
                _board.MovePiece(_selectedX, _selectedY, x, y, promote);
                _board.RecordMove(fromX, fromY, x, y, promote);
                ClearSelection();
                CheckAndStartCpuTurn();
                return;
            }

            // 自分の駒を選択
            var piece = _board.GetPiece(x, y);
            if (piece != null && piece.Owner == _board.CurrentPlayer)
            {
                _selectedX = x;
                _selectedY = y;
                _selectedHandPiece = null;
                _validMoves = _board.GetValidMoves(x, y);
            }
            else
            {
                ClearSelection();
            }
        }

        private void CheckAndStartCpuTurn()
        {
            if (_isCpuMode && _board.CurrentPlayer == _cpuPlayer)
            {
                _ = StartCpuThinkingAsync();
            }
        }

        private void HandleHandPieceClick(int mouseX, int mouseY)
        {
            // 先手の持ち駒エリア
            if (_board.CurrentPlayer == Player.Sente &&
                mouseY >= BoardOffsetY + CellSize * 9 + 45 && mouseY < BoardOffsetY + CellSize * 9 + 75)
            {
                SelectHandPiece(_board.SenteHand, mouseX, 10);
            }
            // 後手の持ち駒エリア
            else if (_board.CurrentPlayer == Player.Gote &&
                     mouseY >= 35 && mouseY < 65)
            {
                SelectHandPiece(_board.GoteHand, mouseX, 10);
            }
            else
            {
                ClearSelection();
            }
        }

        private void SelectHandPiece(List<Piece> hand, int mouseX, int startX)
        {
            var grouped = hand.GroupBy(p => p.Type)
                              .OrderByDescending(gr => GetPieceOrder(gr.Key))
                              .ToList();

            int offsetX = 0;
            foreach (var group in grouped)
            {
                if (mouseX >= startX + offsetX && mouseX < startX + offsetX + 40)
                {
                    _selectedHandPiece = group.First();
                    _selectedX = -1;
                    _selectedY = -1;
                    _validMoves.Clear();
                    return;
                }
                offsetX += 45;
            }

            ClearSelection();
        }

        private void ClearSelection()
        {
            _selectedX = -1;
            _selectedY = -1;
            _selectedHandPiece = null;
            _validMoves.Clear();
        }
    }
}
