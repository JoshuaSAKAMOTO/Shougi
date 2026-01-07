namespace Shougi
{
    /// <summary>
    /// 駒の種類
    /// </summary>
    public enum PieceType
    {
        None,       // なし
        King,       // 王将・玉将
        Rook,       // 飛車
        Bishop,     // 角行
        Gold,       // 金将
        Silver,     // 銀将
        Knight,     // 桂馬
        Lance,      // 香車
        Pawn,       // 歩兵

        // 成り駒
        PromotedRook,   // 龍王（成飛車）
        PromotedBishop, // 龍馬（成角）
        PromotedSilver, // 成銀
        PromotedKnight, // 成桂
        PromotedLance,  // 成香
        PromotedPawn    // と金
    }

    /// <summary>
    /// プレイヤー（先手・後手）
    /// </summary>
    public enum Player
    {
        None,
        Sente,  // 先手（下側）
        Gote    // 後手（上側）
    }

    /// <summary>
    /// 盤上の駒を表すクラス
    /// </summary>
    public class Piece
    {
        public PieceType Type { get; set; }
        public Player Owner { get; set; }

        public Piece(PieceType type, Player owner)
        {
            Type = type;
            Owner = owner;
        }

        /// <summary>
        /// 駒の表示名を取得
        /// </summary>
        public string GetDisplayName()
        {
            return Type switch
            {
                PieceType.King => Owner == Player.Sente ? "王" : "玉",
                PieceType.Rook => "飛",
                PieceType.Bishop => "角",
                PieceType.Gold => "金",
                PieceType.Silver => "銀",
                PieceType.Knight => "桂",
                PieceType.Lance => "香",
                PieceType.Pawn => "歩",
                PieceType.PromotedRook => "龍",
                PieceType.PromotedBishop => "馬",
                PieceType.PromotedSilver => "全",
                PieceType.PromotedKnight => "圭",
                PieceType.PromotedLance => "杏",
                PieceType.PromotedPawn => "と",
                _ => ""
            };
        }

        /// <summary>
        /// 成ることができるかどうか
        /// </summary>
        public bool CanPromote()
        {
            return Type switch
            {
                PieceType.Rook or PieceType.Bishop or PieceType.Silver or
                PieceType.Knight or PieceType.Lance or PieceType.Pawn => true,
                _ => false
            };
        }

        /// <summary>
        /// 成り駒かどうか
        /// </summary>
        public bool IsPromoted()
        {
            return Type >= PieceType.PromotedRook;
        }

        /// <summary>
        /// 成る
        /// </summary>
        public void Promote()
        {
            Type = Type switch
            {
                PieceType.Rook => PieceType.PromotedRook,
                PieceType.Bishop => PieceType.PromotedBishop,
                PieceType.Silver => PieceType.PromotedSilver,
                PieceType.Knight => PieceType.PromotedKnight,
                PieceType.Lance => PieceType.PromotedLance,
                PieceType.Pawn => PieceType.PromotedPawn,
                _ => Type
            };
        }

        /// <summary>
        /// 成りを解除（持ち駒になる時）
        /// </summary>
        public void Unpromote()
        {
            Type = Type switch
            {
                PieceType.PromotedRook => PieceType.Rook,
                PieceType.PromotedBishop => PieceType.Bishop,
                PieceType.PromotedSilver => PieceType.Silver,
                PieceType.PromotedKnight => PieceType.Knight,
                PieceType.PromotedLance => PieceType.Lance,
                PieceType.PromotedPawn => PieceType.Pawn,
                _ => Type
            };
        }
    }
}
