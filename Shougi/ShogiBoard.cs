namespace Shougi
{
    /// <summary>
    /// 将棋盤の状態を管理するクラス
    /// </summary>
    public class ShogiBoard
    {
        // 9x9の将棋盤（0-indexedで、[列, 行] = [x, y]）
        // 座標系: 左上が(0,0)、右下が(8,8)
        // 先手から見て、左上が9一、右下が1九
        private Piece?[,] _board = new Piece?[9, 9];

        // 持ち駒
        public List<Piece> SenteHand { get; } = new();
        public List<Piece> GoteHand { get; } = new();

        // 現在の手番
        public Player CurrentPlayer { get; private set; } = Player.Sente;

        public ShogiBoard()
        {
            InitializeBoard();
        }

        /// <summary>
        /// 盤面を初期配置にする
        /// </summary>
        public void InitializeBoard()
        {
            _board = new Piece?[9, 9];
            SenteHand.Clear();
            GoteHand.Clear();
            CurrentPlayer = Player.Sente;

            // 後手の駒（上側、0-2行目）
            // 1段目（y=0）
            _board[0, 0] = new Piece(PieceType.Lance, Player.Gote);
            _board[1, 0] = new Piece(PieceType.Knight, Player.Gote);
            _board[2, 0] = new Piece(PieceType.Silver, Player.Gote);
            _board[3, 0] = new Piece(PieceType.Gold, Player.Gote);
            _board[4, 0] = new Piece(PieceType.King, Player.Gote);
            _board[5, 0] = new Piece(PieceType.Gold, Player.Gote);
            _board[6, 0] = new Piece(PieceType.Silver, Player.Gote);
            _board[7, 0] = new Piece(PieceType.Knight, Player.Gote);
            _board[8, 0] = new Piece(PieceType.Lance, Player.Gote);

            // 2段目（y=1）
            _board[1, 1] = new Piece(PieceType.Rook, Player.Gote);
            _board[7, 1] = new Piece(PieceType.Bishop, Player.Gote);

            // 3段目（y=2）
            for (int x = 0; x < 9; x++)
            {
                _board[x, 2] = new Piece(PieceType.Pawn, Player.Gote);
            }

            // 先手の駒（下側、6-8行目）
            // 7段目（y=6）
            for (int x = 0; x < 9; x++)
            {
                _board[x, 6] = new Piece(PieceType.Pawn, Player.Sente);
            }

            // 8段目（y=7）
            _board[1, 7] = new Piece(PieceType.Bishop, Player.Sente);
            _board[7, 7] = new Piece(PieceType.Rook, Player.Sente);

            // 9段目（y=8）
            _board[0, 8] = new Piece(PieceType.Lance, Player.Sente);
            _board[1, 8] = new Piece(PieceType.Knight, Player.Sente);
            _board[2, 8] = new Piece(PieceType.Silver, Player.Sente);
            _board[3, 8] = new Piece(PieceType.Gold, Player.Sente);
            _board[4, 8] = new Piece(PieceType.King, Player.Sente);
            _board[5, 8] = new Piece(PieceType.Gold, Player.Sente);
            _board[6, 8] = new Piece(PieceType.Silver, Player.Sente);
            _board[7, 8] = new Piece(PieceType.Knight, Player.Sente);
            _board[8, 8] = new Piece(PieceType.Lance, Player.Sente);
        }

        /// <summary>
        /// 指定位置の駒を取得
        /// </summary>
        public Piece? GetPiece(int x, int y)
        {
            if (x < 0 || x >= 9 || y < 0 || y >= 9)
                return null;
            return _board[x, y];
        }

        /// <summary>
        /// 指定位置に駒を配置
        /// </summary>
        public void SetPiece(int x, int y, Piece? piece)
        {
            if (x >= 0 && x < 9 && y >= 0 && y < 9)
            {
                _board[x, y] = piece;
            }
        }

        /// <summary>
        /// 駒を移動する
        /// </summary>
        public bool MovePiece(int fromX, int fromY, int toX, int toY, bool promote = false)
        {
            var piece = GetPiece(fromX, fromY);
            if (piece == null || piece.Owner != CurrentPlayer)
                return false;

            // 移動可能かチェック
            var validMoves = GetValidMoves(fromX, fromY);
            if (!validMoves.Any(m => m.x == toX && m.y == toY))
                return false;

            // 移動先に相手の駒があれば取る
            var targetPiece = GetPiece(toX, toY);
            if (targetPiece != null)
            {
                targetPiece.Unpromote();
                targetPiece.Owner = CurrentPlayer;
                if (CurrentPlayer == Player.Sente)
                    SenteHand.Add(targetPiece);
                else
                    GoteHand.Add(targetPiece);
            }

            // 駒を移動
            SetPiece(fromX, fromY, null);
            if (promote && piece.CanPromote() && !piece.IsPromoted())
            {
                piece.Promote();
            }
            SetPiece(toX, toY, piece);

            // 手番を交代
            CurrentPlayer = CurrentPlayer == Player.Sente ? Player.Gote : Player.Sente;

            return true;
        }

        /// <summary>
        /// 持ち駒を打つ
        /// </summary>
        public bool DropPiece(Piece piece, int toX, int toY)
        {
            // 既に駒がある場所には打てない
            if (GetPiece(toX, toY) != null)
                return false;

            // 二歩チェック
            if (piece.Type == PieceType.Pawn)
            {
                for (int y = 0; y < 9; y++)
                {
                    var p = GetPiece(toX, y);
                    if (p != null && p.Type == PieceType.Pawn && p.Owner == CurrentPlayer)
                        return false;
                }
            }

            // 行き所のない駒のチェック
            if (CurrentPlayer == Player.Sente)
            {
                if (piece.Type == PieceType.Pawn && toY == 0) return false;
                if (piece.Type == PieceType.Lance && toY == 0) return false;
                if (piece.Type == PieceType.Knight && toY <= 1) return false;
            }
            else
            {
                if (piece.Type == PieceType.Pawn && toY == 8) return false;
                if (piece.Type == PieceType.Lance && toY == 8) return false;
                if (piece.Type == PieceType.Knight && toY >= 7) return false;
            }

            // 持ち駒から削除
            var hand = CurrentPlayer == Player.Sente ? SenteHand : GoteHand;
            if (!hand.Remove(piece))
                return false;

            // 盤上に配置
            SetPiece(toX, toY, piece);

            // 手番を交代
            CurrentPlayer = CurrentPlayer == Player.Sente ? Player.Gote : Player.Sente;

            return true;
        }

        /// <summary>
        /// 指定位置の駒の移動可能な場所を取得
        /// </summary>
        public List<(int x, int y)> GetValidMoves(int x, int y)
        {
            var moves = new List<(int x, int y)>();
            var piece = GetPiece(x, y);
            if (piece == null) return moves;

            var direction = piece.Owner == Player.Sente ? -1 : 1; // 先手は上向き、後手は下向き

            switch (piece.Type)
            {
                case PieceType.King:
                    AddMoveIfValid(moves, piece.Owner, x - 1, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y + 1);
                    AddMoveIfValid(moves, piece.Owner, x, y + 1);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y + 1);
                    break;

                case PieceType.Rook:
                    AddLineMoves(moves, piece.Owner, x, y, 0, -1); // 上
                    AddLineMoves(moves, piece.Owner, x, y, 0, 1);  // 下
                    AddLineMoves(moves, piece.Owner, x, y, -1, 0); // 左
                    AddLineMoves(moves, piece.Owner, x, y, 1, 0);  // 右
                    break;

                case PieceType.PromotedRook:
                    AddLineMoves(moves, piece.Owner, x, y, 0, -1);
                    AddLineMoves(moves, piece.Owner, x, y, 0, 1);
                    AddLineMoves(moves, piece.Owner, x, y, -1, 0);
                    AddLineMoves(moves, piece.Owner, x, y, 1, 0);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y + 1);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y + 1);
                    break;

                case PieceType.Bishop:
                    AddLineMoves(moves, piece.Owner, x, y, -1, -1);
                    AddLineMoves(moves, piece.Owner, x, y, 1, -1);
                    AddLineMoves(moves, piece.Owner, x, y, -1, 1);
                    AddLineMoves(moves, piece.Owner, x, y, 1, 1);
                    break;

                case PieceType.PromotedBishop:
                    AddLineMoves(moves, piece.Owner, x, y, -1, -1);
                    AddLineMoves(moves, piece.Owner, x, y, 1, -1);
                    AddLineMoves(moves, piece.Owner, x, y, -1, 1);
                    AddLineMoves(moves, piece.Owner, x, y, 1, 1);
                    AddMoveIfValid(moves, piece.Owner, x, y - 1);
                    AddMoveIfValid(moves, piece.Owner, x, y + 1);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y);
                    break;

                case PieceType.Gold:
                case PieceType.PromotedSilver:
                case PieceType.PromotedKnight:
                case PieceType.PromotedLance:
                case PieceType.PromotedPawn:
                    AddMoveIfValid(moves, piece.Owner, x, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y);
                    AddMoveIfValid(moves, piece.Owner, x, y - direction);
                    break;

                case PieceType.Silver:
                    AddMoveIfValid(moves, piece.Owner, x, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y + direction);
                    AddMoveIfValid(moves, piece.Owner, x - 1, y - direction);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y - direction);
                    break;

                case PieceType.Knight:
                    AddMoveIfValid(moves, piece.Owner, x - 1, y + direction * 2);
                    AddMoveIfValid(moves, piece.Owner, x + 1, y + direction * 2);
                    break;

                case PieceType.Lance:
                    AddLineMoves(moves, piece.Owner, x, y, 0, direction);
                    break;

                case PieceType.Pawn:
                    AddMoveIfValid(moves, piece.Owner, x, y + direction);
                    break;
            }

            return moves;
        }

        /// <summary>
        /// 成れるかどうかをチェック
        /// </summary>
        public bool CanPromoteMove(int fromX, int fromY, int toX, int toY)
        {
            var piece = GetPiece(fromX, fromY);
            if (piece == null || !piece.CanPromote() || piece.IsPromoted())
                return false;

            // 敵陣に入る、または敵陣から出る場合に成れる
            if (piece.Owner == Player.Sente)
            {
                return toY <= 2 || fromY <= 2;
            }
            else
            {
                return toY >= 6 || fromY >= 6;
            }
        }

        /// <summary>
        /// 成らなければならないかどうか
        /// </summary>
        public bool MustPromote(int fromX, int fromY, int toX, int toY)
        {
            var piece = GetPiece(fromX, fromY);
            if (piece == null || !piece.CanPromote() || piece.IsPromoted())
                return false;

            if (piece.Owner == Player.Sente)
            {
                if (piece.Type == PieceType.Pawn && toY == 0) return true;
                if (piece.Type == PieceType.Lance && toY == 0) return true;
                if (piece.Type == PieceType.Knight && toY <= 1) return true;
            }
            else
            {
                if (piece.Type == PieceType.Pawn && toY == 8) return true;
                if (piece.Type == PieceType.Lance && toY == 8) return true;
                if (piece.Type == PieceType.Knight && toY >= 7) return true;
            }

            return false;
        }

        private void AddMoveIfValid(List<(int x, int y)> moves, Player owner, int x, int y)
        {
            if (x < 0 || x >= 9 || y < 0 || y >= 9)
                return;

            var piece = GetPiece(x, y);
            if (piece == null || piece.Owner != owner)
            {
                moves.Add((x, y));
            }
        }

        private void AddLineMoves(List<(int x, int y)> moves, Player owner, int startX, int startY, int dx, int dy)
        {
            int x = startX + dx;
            int y = startY + dy;

            while (x >= 0 && x < 9 && y >= 0 && y < 9)
            {
                var piece = GetPiece(x, y);
                if (piece == null)
                {
                    moves.Add((x, y));
                }
                else
                {
                    if (piece.Owner != owner)
                    {
                        moves.Add((x, y));
                    }
                    break;
                }

                x += dx;
                y += dy;
            }
        }

        // 指し手の履歴（SFEN形式）
        private List<string> _moveHistory = new();
        public IReadOnlyList<string> MoveHistory => _moveHistory;

        /// <summary>
        /// SFEN形式で現在の局面を取得
        /// </summary>
        public string ToSfen()
        {
            var sb = new System.Text.StringBuilder();

            // 盤面
            for (int y = 0; y < 9; y++)
            {
                int emptyCount = 0;
                for (int x = 0; x < 9; x++)
                {
                    var piece = GetPiece(x, y);
                    if (piece == null)
                    {
                        emptyCount++;
                    }
                    else
                    {
                        if (emptyCount > 0)
                        {
                            sb.Append(emptyCount);
                            emptyCount = 0;
                        }
                        sb.Append(PieceToSfen(piece));
                    }
                }
                if (emptyCount > 0)
                {
                    sb.Append(emptyCount);
                }
                if (y < 8) sb.Append('/');
            }

            // 手番
            sb.Append(CurrentPlayer == Player.Sente ? " b " : " w ");

            // 持ち駒
            var handStr = HandToSfen();
            sb.Append(string.IsNullOrEmpty(handStr) ? "-" : handStr);

            // 手数
            sb.Append(" 1");

            return sb.ToString();
        }

        private string PieceToSfen(Piece piece)
        {
            string c = piece.Type switch
            {
                PieceType.King => "K",
                PieceType.Rook => "R",
                PieceType.Bishop => "B",
                PieceType.Gold => "G",
                PieceType.Silver => "S",
                PieceType.Knight => "N",
                PieceType.Lance => "L",
                PieceType.Pawn => "P",
                PieceType.PromotedRook => "+R",
                PieceType.PromotedBishop => "+B",
                PieceType.PromotedSilver => "+S",
                PieceType.PromotedKnight => "+N",
                PieceType.PromotedLance => "+L",
                PieceType.PromotedPawn => "+P",
                _ => ""
            };

            return piece.Owner == Player.Sente ? c : c.ToLower();
        }

        private string HandToSfen()
        {
            var sb = new System.Text.StringBuilder();

            // 先手の持ち駒
            AppendHandPieces(sb, SenteHand, true);
            // 後手の持ち駒
            AppendHandPieces(sb, GoteHand, false);

            return sb.ToString();
        }

        private void AppendHandPieces(System.Text.StringBuilder sb, List<Piece> hand, bool isSente)
        {
            var order = new[] { PieceType.Rook, PieceType.Bishop, PieceType.Gold, PieceType.Silver, PieceType.Knight, PieceType.Lance, PieceType.Pawn };

            foreach (var type in order)
            {
                int count = hand.Count(p => p.Type == type);
                if (count > 0)
                {
                    string c = type switch
                    {
                        PieceType.Rook => "R",
                        PieceType.Bishop => "B",
                        PieceType.Gold => "G",
                        PieceType.Silver => "S",
                        PieceType.Knight => "N",
                        PieceType.Lance => "L",
                        PieceType.Pawn => "P",
                        _ => ""
                    };

                    if (!isSente) c = c.ToLower();

                    if (count > 1)
                    {
                        sb.Append(count);
                    }
                    sb.Append(c);
                }
            }
        }

        /// <summary>
        /// USI形式の指し手を適用
        /// </summary>
        public bool ApplyUsiMove(string usiMove)
        {
            if (string.IsNullOrEmpty(usiMove) || usiMove == "resign" || usiMove == "win")
                return false;

            // 駒打ち: "P*5e" のような形式
            if (usiMove.Length >= 4 && usiMove[1] == '*')
            {
                var pieceChar = char.ToUpper(usiMove[0]);
                var toX = 9 - (usiMove[2] - '0');
                var toY = usiMove[3] - 'a';

                var pieceType = CharToPieceType(pieceChar);
                var hand = CurrentPlayer == Player.Sente ? SenteHand : GoteHand;
                var piece = hand.FirstOrDefault(p => p.Type == pieceType);

                if (piece != null)
                {
                    return DropPiece(piece, toX, toY);
                }
                return false;
            }

            // 通常の移動: "7g7f" または "7g7f+" のような形式
            if (usiMove.Length >= 4)
            {
                var fromX = 9 - (usiMove[0] - '0');
                var fromY = usiMove[1] - 'a';
                var toX = 9 - (usiMove[2] - '0');
                var toY = usiMove[3] - 'a';
                var promote = usiMove.Length > 4 && usiMove[4] == '+';

                return MovePieceForEngine(fromX, fromY, toX, toY, promote);
            }

            return false;
        }

        /// <summary>
        /// エンジン用の駒移動（移動可能チェックをスキップ）
        /// </summary>
        private bool MovePieceForEngine(int fromX, int fromY, int toX, int toY, bool promote)
        {
            var piece = GetPiece(fromX, fromY);
            if (piece == null)
                return false;

            // 移動先に相手の駒があれば取る
            var targetPiece = GetPiece(toX, toY);
            if (targetPiece != null)
            {
                targetPiece.Unpromote();
                targetPiece.Owner = CurrentPlayer;
                if (CurrentPlayer == Player.Sente)
                    SenteHand.Add(targetPiece);
                else
                    GoteHand.Add(targetPiece);
            }

            // 駒を移動
            SetPiece(fromX, fromY, null);
            if (promote && piece.CanPromote() && !piece.IsPromoted())
            {
                piece.Promote();
            }
            SetPiece(toX, toY, piece);

            // 手番を交代
            CurrentPlayer = CurrentPlayer == Player.Sente ? Player.Gote : Player.Sente;

            return true;
        }

        private PieceType CharToPieceType(char c)
        {
            return c switch
            {
                'K' => PieceType.King,
                'R' => PieceType.Rook,
                'B' => PieceType.Bishop,
                'G' => PieceType.Gold,
                'S' => PieceType.Silver,
                'N' => PieceType.Knight,
                'L' => PieceType.Lance,
                'P' => PieceType.Pawn,
                _ => PieceType.None
            };
        }

        /// <summary>
        /// 指し手をUSI形式で記録
        /// </summary>
        public void RecordMove(int fromX, int fromY, int toX, int toY, bool promote, bool isDrop = false, PieceType dropPiece = PieceType.None)
        {
            string move;
            if (isDrop)
            {
                char pieceChar = dropPiece switch
                {
                    PieceType.Rook => 'R',
                    PieceType.Bishop => 'B',
                    PieceType.Gold => 'G',
                    PieceType.Silver => 'S',
                    PieceType.Knight => 'N',
                    PieceType.Lance => 'L',
                    PieceType.Pawn => 'P',
                    _ => '?'
                };
                move = $"{pieceChar}*{9 - toX}{(char)('a' + toY)}";
            }
            else
            {
                move = $"{9 - fromX}{(char)('a' + fromY)}{9 - toX}{(char)('a' + toY)}";
                if (promote) move += "+";
            }
            _moveHistory.Add(move);
        }

        /// <summary>
        /// 指し手履歴を含むSFEN文字列を取得
        /// </summary>
        public string GetPositionCommand()
        {
            if (_moveHistory.Count == 0)
            {
                return "startpos";
            }
            return "startpos moves " + string.Join(" ", _moveHistory);
        }
    }
}
