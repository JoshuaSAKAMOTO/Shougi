# 将棋

C# / WinForms で作成したシンプルな将棋ソフトです。

![スクリーンショット](screenshot.png)

## 機能

- 9x9 の将棋盤で対局可能
- すべての駒の動きを実装（成り・持ち駒含む）
- 移動可能なマスのハイライト表示
- 二歩・行き所のない駒のチェック
- **USI プロトコル対応の CPU 対戦機能**（やねうら王など）

## 動作環境

- Windows
- .NET 10.0 以上

## ビルド方法

```bash
cd Shougi
dotnet build
```

## 実行方法

```bash
cd Shougi
dotnet run
```

## 遊び方

### 基本操作

1. 自分の駒をクリックして選択（黄色でハイライト）
2. 移動可能なマスが緑色で表示される
3. 緑色のマスをクリックして駒を移動
4. 敵陣（相手側の3段）に入ると「成りますか？」と確認される

### 持ち駒

- 相手の駒を取ると画面下部（先手）または上部（後手）に持ち駒として表示
- 持ち駒をクリックして選択し、空いているマスをクリックして打つ

### CPU 対戦

1. 「CPU対戦」ボタンをクリック
2. USI 対応の将棋エンジン（.exe）を選択
3. CPU に先手を持たせるかどうかを選択
4. 対局開始

#### 対応エンジン

USI（Universal Shogi Interface）プロトコルに対応した将棋エンジンが使用できます。

- [やねうら王](https://github.com/yaneurao/YaneuraOu) - 推奨
- その他 USI 対応エンジン

## ファイル構成

```
Shougi/
├── Shougi.slnx          # ソリューションファイル
├── README.md
├── screenshot.png
└── Shougi/
    ├── Shougi.csproj    # プロジェクトファイル
    ├── Program.cs       # エントリーポイント
    ├── Form1.cs         # メインフォーム（UI）
    ├── PieceType.cs     # 駒の種類・データモデル
    ├── ShogiBoard.cs    # 盤面のロジック
    └── UsiEngine.cs     # USI エンジン通信
```

## ライセンス

MIT License
