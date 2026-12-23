"""Build cars_database.json (33 vehicles), characters_database.json (13 anime girls), and story_episodes.json (12 episodes)."""

import json
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
DATA_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Data")

CAR_SPECS = [
    ("subaru_levorg_vm", "PLEIADES", "TOURER GT-S", "VM-G", "AWD", "Boxer4", "TwinScroll Turbo", 300, 40.8, 1550, 6800, 6, 245, 292, 326, "#1E3E8C", "ボクサーターボと四駆トラクションを併せ持つ高速スポーツツアラー。"),
    ("subaru_wrx_vab", "PLEIADES", "V-REX TYPE-S", "VAB", "AWD", "Boxer4", "TwinScroll Turbo", 308, 43.0, 1480, 8000, 6, 255, 304, 336, "#0A56C8", "高回転EJ系水平対向ターボ。首都高JCTの立ち上がりは異次元の速さ。"),
    ("subaru_impreza_gc8", "PLEIADES", "IMPULSE 22-ST", "GC-8", "AWD", "Boxer4", "Turbo", 280, 36.0, 1270, 7900, 5, 250, 302, 334, "#1248B8", "軽量ボディに豪快なドッカンターボを積む90年代の蒼き伝説。"),
    ("subaru_rex_k21", "PLEIADES", "REGIS 360-GSR", "K-21", "RR", "Inline4", "TwinCarb NA", 36, 3.8, 535, 7000, 4, 145, 225, 295, "#E8B931", "極小軽量RR。フルチューンすれば異端のジャイアントキラーに変貌する。"),
    ("subaru_360_k111", "PLEIADES", "TENTOU 360", "K-111", "RR", "Inline4", "AirCooled", 25, 3.0, 385, 5500, 4, 130, 210, 285, "#F0EAD8", "愛らしい丸ドームボディの元祖国民車。湾岸を駆ければ奇跡の主役。"),
    ("nissan_gtr_r35", "NISSEI", "GT-REX", "VR-35", "AWD", "Inline6", "TwinTurbo", 570, 65.0, 1760, 7100, 6, 315, 328, 358, "#2A2F38", "マルチパフォーマンスの絶対王者。矢のように直線もコーナーも切り裂く。"),
    ("nissan_skyline_r32", "NISSEI", "STARLINE GT-RS", "BN-32", "AWD", "Inline6", "TwinTurbo", 280, 36.0, 1430, 8000, 5, 258, 312, 344, "#464A52", "湾岸最高速カルチャーを築いた伝説のRB26ツインターボ搭載クーペ。"),
    ("nissan_skyline_r33", "NISSEI", "STARLINE GT-RS V", "BC-33", "AWD", "Inline6", "TwinTurbo", 280, 37.5, 1530, 8000, 5, 260, 314, 346, "#2E1C47", "ロングホイールベースが生む300km/hオーバーの圧倒的直進安定性。"),
    ("nissan_skyline_r34", "NISSEI", "STARLINE GT-RS SPEC-N", "BN-34", "AWD", "Inline6", "TwinTurbo", 280, 40.0, 1560, 8000, 6, 265, 318, 352, "#0C66D4", "第2世代Rの完成形。太く研ぎ澄まされたトルクで夜の首都高を支配する。"),
    ("mazda_rx8", "MATSUKAZE", "ROTOR-8 TYPE-RS", "SE-3P", "FR", "Rotary13B", "NA Rotary", 235, 22.0, 1310, 9000, 6, 240, 290, 326, "#B31826", "9000rpmまで淀みなく吹け上がる自然吸気ロータリーの4ドアクーペ。"),
    ("mazda_rx7_fc3s", "MATSUKAZE", "SAVAN R-7", "FC-3S", "FR", "Rotary13B", "Turbo", 215, 28.0, 1250, 7500, 5, 246, 300, 334, "#ECEFF4", "冷静沈着な理論派ロータリー使いの愛機。シャープな回頭性が武器。"),
    ("mazda_rx7_fd3s", "MATSUKAZE", "EFINA R-7 SPIRIT", "FD-3S", "FR", "Rotary13B", "Seq TwinTurbo", 280, 32.0, 1260, 8000, 5, 258, 312, 345, "#F2C21A", "究極の前後バランスと滑らかな空力ボディを持つ黄金のロータリー戦士。"),
    ("mazda_roadster_nd", "MATSUKAZE", "WINDSTER RS", "ND-5R", "FR", "Inline4", "NA DOHC", 184, 20.9, 1020, 7500, 6, 228, 282, 318, "#B8111E", "1トン級の軽快なオープン2シーター。C1のタイトコーナーで無類の楽しさ。"),
    ("toyota_levin_ae86", "TOYOKAZE", "RAYVIN GT-APEX", "AE-86", "FR", "Inline4", "NA 16V", 130, 15.2, 925, 7700, 5, 205, 285, 322, "#F2F2F0", "白黒パンダカラーの固定角目クーペ。超軽量FRが夜の環状線で咆哮する。"),
    ("toyota_levin_ae92", "TOYOKAZE", "RAYVIN GT-SUPER", "AE-92", "FF", "Inline4", "Supercharger", 165, 21.0, 1070, 7400, 5, 218, 286, 320, "#D42A2F", "鋭いレスポンスのスーパーチャージャー仕様。安定感の高いFFクーペ。"),
    ("toyota_levin_ae111", "TOYOKAZE", "RAYVIN BZ-SPEC", "AE-111", "FF", "Inline4", "NA 20V", 165, 16.5, 1080, 8000, 6, 224, 290, 324, "#F0F2F6", "4連スロットルが奏でる澄んだ高回転サウンドが持ち味の軽量FFマシン。"),
    ("toyota_86_gn6", "TOYOKAZE", "HACHI-ROKU GT", "GN-6", "FR", "Boxer4", "NA Boxer", 207, 21.6, 1250, 7400, 6, 232, 292, 328, "#E85D1A", "現代に甦った低重心ライトウェイトFR。素直な操縦性と高いチューニング耐性。"),
    ("toyota_supra_jza70", "TOYOKAZE", "SUPERIA 2.5GT-T", "JZ-70", "FR", "Inline6", "TwinTurbo", 280, 37.0, 1520, 7000, 5, 252, 308, 342, "#144D36", "ロングノーズに1JZ直6ツインターボを収めた80年代末の硬派GT。"),
    ("toyota_supra_jza80", "TOYOKAZE", "SUPERIA RZ-TWIN", "JZ-80", "FR", "Inline6", "TwinTurbo", 280, 46.0, 1510, 7000, 6, 265, 322, 358, "#DCE0E5", "怒涛の2JZターボ。湾岸300km/hオーバーを涼しい顔で駆け抜ける怪物。"),
    ("dmc_delorean_dmc12", "CHRONO MOTOR", "STAINLESS D-12", "DM-12", "RR", "Exotic", "V6 NA", 132, 21.2, 1230, 6000, 5, 212, 288, 326, "#BFC6CC", "無塗装ヘアラインステンレスの楔形ボディ。時空を超える気分の異色マシン。"),
    ("opel_calibra", "RÜSSEL", "CALIBRE TURBO 4x4", "C-20T", "AWD", "Inline4", "Turbo", 204, 28.6, 1380, 6800, 6, 245, 302, 336, "#1E5AA8", "Cd値0.26の圧倒的エアロフォルム。最高速ステージで真価を発揮する欧州クーペ。"),
    ("alfa_155_v6_ti", "MILANO CORSE", "155 V6 TOURING-TI", "MC-155", "AWD", "Exotic", "V6 HighRev", 420, 33.0, 1060, 11500, 6, 292, 322, 354, "#CC151D", "DTMを席巻した深紅のワイドボディマシン。超高回転V6が夜の首都高を震わせる。"),
    ("alfa_159", "MILANO CORSE", "159 TI-Q4", "MC-159", "AWD", "Exotic", "V6 Q4", 260, 32.8, 1680, 6800, 6, 246, 296, 330, "#7E121E", "精悍な6眼ライトと逆三角形グリルのイタリアン・スポーツセダン。"),
    ("alfa_brera", "MILANO CORSE", "BREZZA S-Q4", "MC-939", "AWD", "Exotic", "V6 Q4", 260, 32.8, 1580, 6800, 6, 250, 300, 334, "#B51822", "彫刻的なリアハッチを持つ艶やかなシューティングブレーククーペ。"),
    ("ferrari_f40", "SCUDERIA FIORANO", "TIPO-40 COMPETIZIONE", "SF-40", "MR", "Exotic", "V8 TwinTurbo", 478, 58.8, 1100, 7600, 5, 324, 342, 372, "#D40E1A", "史上最も過激なツインターボ・ミッドシップ。鋭利な楔形で320km/hの壁を破る。"),
    ("ferrari_f50", "SCUDERIA FIORANO", "TIPO-50 BARCHETTA", "SF-50", "MR", "Exotic", "V12 NA F1", 520, 48.0, 1230, 8500, 6, 325, 344, 374, "#DC141E", "F1由来の自然吸気V12を背負うオープンバルケッタ。甲高い咆哮は鳥肌モノ。"),
    ("ferrari_enzo", "SCUDERIA FIORANO", "COMMENDATORE V12", "SF-60", "MR", "Exotic", "V12 NA", 660, 67.0, 1365, 8200, 6, 345, 358, 382, "#D60B18", "F1ノーズを纏った創始者へのオマージュ。圧倒的空力で湾岸を制圧する。"),
    ("ferrari_laferrari", "SCUDERIA FIORANO", "LA SCUDERIA HY-V12", "SF-150", "MR", "Exotic", "V12 Hybrid", 963, 91.8, 1345, 9250, 7, 352, 366, 392, "#D80A18", "V12と電気モーターの融合。異次元の加速力で夜の闇を切り裂くハイパーカー。"),
    ("ferrari_sp12_ec", "SCUDERIA FIORANO", "SP-12 BOXER TRIBUTO", "SP-12EC", "MR", "Exotic", "V8 NA Special", 570, 55.0, 1380, 9000, 7, 328, 348, 376, "#CE111B", "512BBの赤×黒ツートンを現代の造形へ昇華させた世界でただ一台の特別仕立て。"),
    ("ferrari_f80", "SCUDERIA FIORANO", "TIPO-80 HYPER-V6", "SF-80", "AWD", "Exotic", "V6 Hybrid TT", 1200, 102.0, 1525, 9200, 8, 360, 376, 402, "#C90F1A", "漆黒のバイザーノーズが放つ威圧感。新時代の頂点に君臨するモンスターマシン。"),
    ("bmw_m3_e46", "BAVARIA MOTORWERK", "BM-3 CSL", "E-46", "FR", "Inline6", "NA Straight-6", 360, 37.7, 1385, 8000, 6, 282, 318, 348, "#2556A6", "澄み渡る直6自然吸気サウンド。C1の連続S字を美しく駆け抜ける名機。"),
    ("bmw_m3_e92", "BAVARIA MOTORWERK", "BM-3 V8 COUPE", "E-92", "FR", "Exotic", "V8 HighRev", 420, 40.8, 1600, 8400, 6, 290, 322, 352, "#F0F2F5", "カーボンルーフと高回転V8を擁する洗練されたジャーマン・マッスル。"),
    ("bmw_m3_gtr_e46", "BAVARIA MOTORWERK", "BM-3 GTR STRASSEN-RACE", "E-46R", "FR", "Exotic", "V8 Race Spec", 495, 49.0, 1120, 8200, 6, 306, 336, 368, "#D5DCE4", "銀×青ストライプが眩い伝説のGTレース仕様。ギア鳴りと共に湾岸を駆け抜ける。"),
]

PALETTE_SETS = {
    "DEFAULT": ["#E6EAF0", "#161920", "#C9151E", "#0D55C8", "#F2C21A", "#224B36", "#E85D1A", "#6F288C"],
    "AE86": ["#F2F2F0", "#C91820", "#1A1C22", "#E8B931", "#0C4EA8"],
    "DMC": ["#BFC6CC", "#D5DBE0", "#2A2F36", "#164E94"],
    "GTR": ["#D5DCE4", "#151922", "#C9151E", "#0A52C4"],
}

CHARACTERS = [
    {
        "id": "char_protagonist", "name": "天宮 凛", "title": "夜明けのヒロイン", "carId": "nissan_skyline_r34",
        "themeColor": "#33C8FF", "age": "19", "personality": "元気で真っ直ぐな首都高ルーキー",
        "bio": "夜風とターボ音が大好きな女の子。お気に入りのマシンで首都高のてっぺんを目指すよ！",
        "quoteStart": "「よしっ、今夜も全開でぶっ飛ばすよー！」",
        "quoteOvertake": "「えへへ、抜いちゃった〜！まだまだ踏むよっ！」",
        "quoteHighSpeed": "「きゃーっ！300キロ突破！視界が流れてく〜！」",
    },
    {
        "id": "char_ep01", "name": "藤咲 拓海奈", "title": "環状線の白黒ハチロク", "carId": "toyota_levin_ae86",
        "themeColor": "#E6ECF2", "age": "18", "personality": "マイペース＆天然クーデレ",
        "bio": "寝ぼけ眼のまま深夜のC1を完璧なラインで攻める軽量ハチロク使いの女の子。",
        "quoteStart": "「ん……まだ眠いけど、配達帰りの一本、付き合ってよ」",
        "quoteOvertake": "「あ、イン空いてたから入っちゃった。ごめんね」",
        "quoteHighSpeed": "「わ、ハチロクがちょっと震えてる……すごっ」",
    },
    {
        "id": "char_ep02", "name": "高嶺 涼香", "title": "箱根の白い理論派お姉さん", "carId": "mazda_rx7_fc3s",
        "themeColor": "#B8D8FF", "age": "21", "personality": "知的クール＆実は妹思い",
        "bio": "データと感覚の両方でロータリーを操るメガネお姉さん。首都高の流れを完璧に読む。",
        "quoteStart": "「ふふ、君のライン取り、見せてもらおうかしら」",
        "quoteOvertake": "「計算通り。次のコーナーが勝負どころよ」",
        "quoteHighSpeed": "「悪くない風ね。300キロの世界、美しいわ」",
    },
    {
        "id": "char_ep03", "name": "高嶺 啓奈", "title": "黄金のロータリー・ガール", "carId": "mazda_rx7_fd3s",
        "themeColor": "#FFD23A", "age": "18", "personality": "ツンデレ・負けん気MAX",
        "bio": "涼香の妹で黄色いFDを愛する情熱派。「べ、別にアンタのこと認めたわけじゃないし！」",
        "quoteStart": "「姉ちゃんに勝ったからって調子に乗らないでよね！」",
        "quoteOvertake": "「ふふん！私のFDの加速、追いつけるもんなら追いついて！」",
        "quoteHighSpeed": "「ひゃあっ！スピード出すぎぃ……でも気持ちいい！」",
    },
    {
        "id": "char_ep04", "name": "六連星 蒼依", "title": "蒼きボクサーの元気っ娘", "carId": "subaru_impreza_gc8",
        "themeColor": "#2D7BFF", "age": "19", "personality": "スポーティ＆ポジティブ",
        "bio": "金ホイールとドッカンターボを相棒にするラリー大好きっ娘。四駆の立ち上がりが自慢。",
        "quoteStart": "「ボクサーサウンド全開！いっくよーっ！」",
        "quoteOvertake": "「やったー！トラクションバッチリ決まった！」",
        "quoteHighSpeed": "「300オーバーでも四駆なら安心だよーっ！」",
    },
    {
        "id": "char_ep05", "name": "クラウディア・ロッシ", "title": "ミラノの深紅お嬢様", "carId": "alfa_155_v6_ti",
        "themeColor": "#FF3B45", "age": "20", "personality": "情熱的＆誇り高きお嬢様",
        "bio": "イタリアから来たDTM愛溢れるお嬢様。11,500回転のV6サウンドに胸を躍らせる。",
        "quoteStart": "「ボーノ！東京の夜景に私の真紅の155が映えますわ！」",
        "quoteOvertake": "「オホホ！イタリアン・エレガンスを見せて差し上げます！」",
        "quoteHighSpeed": "「ファンタスティコ！もっと風になりましょう！」",
    },
    {
        "id": "char_ep06", "name": "時任 未来", "title": "ステンレスの時空発明娘", "carId": "dmc_delorean_dmc12",
        "themeColor": "#A7C8E8", "age": "19", "personality": "ハイテンション＆天才肌",
        "bio": "無塗装ステンレスのDM-12を魔改造して湾岸を走るキュートなマッドサイエンティスト。",
        "quoteStart": "「88マイルじゃ物足りないよね！今夜は300キロ実験だよ！」",
        "quoteOvertake": "「わーい！時空が歪みそうなくらい速いよーっ！」",
        "quoteHighSpeed": "「計測限界突破っ！凛ちゃん、最高だよー！」",
    },
    {
        "id": "char_ep07", "name": "黒羽 零奈", "title": "漆黒の姫カット・ガーディアン", "carId": "nissan_skyline_r34",
        "themeColor": "#3A8BFF", "age": "21", "personality": "無口クール＆実は甘いもの好き",
        "bio": "大黒PAで静かに夜空を見つめる黒髪の美少女。アクセルを踏めば容赦ない鬼の速さ。",
        "quoteStart": "「……来るなら来い。私のBN-34は、誰にも譲らない」",
        "quoteOvertake": "「……遅い。もっとアクセルの奥があるはずだ」",
        "quoteHighSpeed": "「……悪くない。風が少しだけ、優しくなった」",
    },
    {
        "id": "char_ep08", "name": "レオナ・ヴェーバー", "title": "銀翼のGTエース少女", "carId": "bmw_m3_gtr_e46",
        "themeColor": "#63B0FF", "age": "20", "personality": "堂々とした騎士系クール娘",
        "bio": "銀と青のストライプを纏う伝説のGTRを駆る欧州のエース。正々堂々とした勝負を好む。",
        "quoteStart": "「素晴らしい夜だな。全力で来い、東洋のスピードスター」",
        "quoteOvertake": "「これがGTマシンの本領だ。ついて来い！」",
        "quoteHighSpeed": "「フッ……心が震えるスピードだ、凛！」",
    },
    {
        "id": "char_ep09", "name": "神崎 竜姫", "title": "ベイエリアの頼れるお姉さま", "carId": "toyota_supra_jza80",
        "themeColor": "#FF80C0", "age": "22", "personality": "姐御肌＆豪快で面倒見抜群",
        "bio": "800PS超のモンスターRZを笑顔で捻じ伏せる湾岸の姉御。後輩の成長を心から喜ぶ。",
        "quoteStart": "「さあ凛ちゃん、お姉さんのRZについて来れるかな〜？」",
        "quoteOvertake": "「あははっ！まだまだお姉さんの方が一枚上手かな！」",
        "quoteHighSpeed": "「最高っ！320キロの湾岸、やっぱりたまんないね！」",
    },
    {
        "id": "char_ep10", "name": "鳳 紅羽", "title": "真紅のミッドナイト・ディーヴァ", "carId": "ferrari_f40",
        "themeColor": "#FF2E54", "age": "23", "personality": "艶やか＆ミステリアス",
        "bio": "雑誌の表紙を飾るトップモデルにして、夜はSF-40を駆る伝説のカリスマドライバー。",
        "quoteStart": "「今夜のランウェイは湾岸線。魅せてちょうだいね？」",
        "quoteOvertake": "「うふふ、赤いテールランプに酔いしれていいのよ」",
        "quoteHighSpeed": "「ああ……この風、どんなドレスよりも素敵ね」",
    },
    {
        "id": "char_ep11", "name": "エリカ・クラプティ", "title": "モデナの赤黒お嬢様", "carId": "ferrari_sp12_ec",
        "themeColor": "#FF5638", "age": "21", "personality": "おっとり優雅＆隠れスピード狂",
        "bio": "512BBの魂を宿すワンオフ機SP-12ECを優雅に操る英国育ちの可憐なコレクター。",
        "quoteStart": "「まあ、可愛らしいライバルさん。よろしくね？」",
        "quoteOvertake": "「ふふっ、音楽のようにリズミカルに抜けましたわ」",
        "quoteHighSpeed": "「まあっ、紅茶がこぼれそうなほど素敵なお速度ですわ！」",
    },
    {
        "id": "char_ep12", "name": "朝倉 魅音", "title": "首都高・零時の女帝", "carId": "ferrari_f80",
        "themeColor": "#BA55FF", "age": "22", "personality": "気高く神秘的な最終ボス美少女",
        "bio": "誰にも捕まらず夜の首都高に君臨する孤高の女帝。漆黒バイザーノーズのSF-80を駆る。",
        "quoteStart": "「ここまで辿り着いたこと、褒めてあげるわ。――さあ、零時の舞を始めましょう」",
        "quoteOvertake": "「ふふ……まだ私の背中は遠いわよ、凛」",
        "quoteHighSpeed": "「素晴らしい……！今夜、新しい伝説が刻まれるのね」",
    },
]

STORY_EPISODES = [
    {
        "episode": 1, "title": "環状線の白黒ハチロク", "subtitle": "ECHO OF THE PANDA",
        "rivalCharId": "char_ep01", "rivalName": "藤咲 拓海奈", "rivalTitle": "峠の天然スピードスター",
        "rivalCarId": "toyota_levin_ae86", "rivalColor": "#F2F2F0", "courseId": "C1Inner", "difficulty": 0, "targetPs": 260,
        "introLines": ["拓海奈「んー……眠いけど、C1の夜風は気持ちいいね」", "凛「やった！噂のパンダハチロクだっ！勝負しよっ！」", "拓海奈「……いいよ。固定角目が見えなくならないように、ちゃんとついて来てね」"],
        "winLines": ["拓海奈「……ふあぁ、すごいね。負けちゃった」", "凛「やったーっ！でもコーナーの抜け方、めちゃくちゃ速かったよ！」", "拓海奈「えへへ、ありがと。次は高嶺姉妹が待ってると思うよ」"],
        "loseLines": ["拓海奈「ん、まだ私のラインの方がちょっと速かったみたい」"],
    },
    {
        "episode": 2, "title": "箱根から来た白い彗星", "subtitle": "THEORIST'S FC",
        "rivalCharId": "char_ep02", "rivalName": "高嶺 涼香", "rivalTitle": "冷静なる公道理論家",
        "rivalCarId": "mazda_rx7_fc3s", "rivalColor": "#ECEFF4", "courseId": "C1Inner", "difficulty": 0, "targetPs": 340,
        "introLines": ["涼香「拓海奈ちゃんを破ったルーキーって、あなたね」", "凛「うっ、なんだかすごく強そうなメガネのお姉さん……！」", "涼香「ふふ、怖がらないで。ロータリーの美しい走り、教えてあげるわ」"],
        "winLines": ["涼香「計算外の伸びね……素敵な才能だわ、凛ちゃん」", "涼香「ただ、ウチの妹の黄色いFDは手強いわよ？」"],
        "loseLines": ["涼香「焦らずに、コーナーの出口を見てアクセルを開けましょうね」"],
    },
    {
        "episode": 3, "title": "黄金のロータリー・ガール", "subtitle": "CANARY IN THE NIGHT",
        "rivalCharId": "char_ep03", "rivalName": "高嶺 啓奈", "rivalTitle": "赤城の閃光ツンデレ",
        "rivalCarId": "mazda_rx7_fd3s", "rivalColor": "#F2C21A", "courseId": "C1Outer", "difficulty": 0, "targetPs": 420,
        "introLines": ["啓奈「ちょっとアンタ！姉ちゃんに勝ったからっていい気にならないでよね！」", "凛「わぁ、ツインテールもFDもピカピカの黄色でかわいい〜！」", "啓奈「っ、か、かわいいとか言うなっ！C1外回り、全開バトルよ！」"],
        "winLines": ["啓奈「うぅ……くそっ！負けたぁ……！」", "啓奈「……でも、楽しかったじゃない。べ、別にアンタのこと認めたわけじゃないからね！」"],
        "loseLines": ["啓奈「ふふん！私のFDの可愛さと速さ、思い知った？」"],
    },
    {
        "episode": 4, "title": "六連星の蒼き覚醒", "subtitle": "BLUE BOXER THUNDER",
        "rivalCharId": "char_ep04", "rivalName": "六連星 蒼依", "rivalTitle": "蒼きボクサー娘",
        "rivalCarId": "subaru_impreza_gc8", "rivalColor": "#1248B8", "courseId": "C1Outer", "difficulty": 1, "targetPs": 480,
        "introLines": ["蒼依「ヤッホー凛ちゃん！ボクサーのドッカンターボ、聴いてくー？」", "凛「わっ、金ホイール超カッコいいっ！絶対負けないよ！」", "蒼依「よしっ、四駆の立ち上がりでぶっちぎっちゃうよ〜！」"],
        "winLines": ["蒼依「わーお、参った〜！すっごくいいバトルだったね！」", "蒼依「今度は湾岸の広いストレートでも走ろうねっ！」"],
        "loseLines": ["蒼依「えへへ、ボクサー四駆のロケットスタートは強烈でしょ！」"],
    },
    {
        "episode": 5, "title": "DTMの赤い刺客", "subtitle": "MILANO SCUDETTO",
        "rivalCharId": "char_ep05", "rivalName": "クラウディア・ロッシ", "rivalTitle": "ミラノの深紅お嬢様",
        "rivalCarId": "alfa_155_v6_ti", "rivalColor": "#CC151D", "courseId": "C1Inner", "difficulty": 1, "targetPs": 540,
        "introLines": ["クラウディア「チャオ、凛さん！私の真紅の155に勝負を申し込まれますの？」", "凛「すっごいワイドボディとウイング……！まるでレーシングカーだね！」", "クラウディア「オホホ！11,500回転のV6オペラ、特等席でお聴かせしますわ！」"],
        "winLines": ["クラウディア「ブラボー！素晴らしいスピードでしたわ！」", "クラウディア「今度お茶会にもぜひお越しくださいませ！」"],
        "loseLines": ["クラウディア「フフッ、イタリアン・ツーリングカーの誇り、いかがでした？」"],
    },
    {
        "episode": 6, "title": "ステンレスの時空翼", "subtitle": "88 MPH TO 300 KM/H",
        "rivalCharId": "char_ep06", "rivalName": "時任 未来", "rivalTitle": "異端の天才発明娘",
        "rivalCarId": "dmc_delorean_dmc12", "rivalColor": "#BFC6CC", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 580,
        "introLines": ["未来「ぴこんっ！ターゲット発見！ねえねえ凛ちゃん、今から湾岸で実験しない？」", "凛「わぁっ、ステンレスのピカピカマシン！本当に飛び立ちそう〜！」", "未来「88マイルじゃ満足できないもん！目指せ300キロ超えタイムジャンプ！」"],
        "winLines": ["未来「きゃっほー！データ最高値出たよー！負けたけど大満足！」", "未来「凛ちゃんの走り、未来の伝説になっちゃうかもね！」"],
        "loseLines": ["未来「テヘペロ♪ 私のカスタムDM-12、速いでしょ〜？」"],
    },
    {
        "episode": 7, "title": "Rの系譜・漆黒の怪鳥", "subtitle": "SPEC-N OVERDRIVE",
        "rivalCharId": "char_ep07", "rivalName": "黒羽 零奈", "rivalTitle": "大黒PAの黒髪守護神",
        "rivalCarId": "nissan_skyline_r34", "rivalColor": "#0C66D4", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 640,
        "introLines": ["零奈「……私のBN-34に挑むのは、君で何人目だろうな」", "凛「クールで綺麗な人……でも絶対に引かないよ！」", "零奈「……いい目だ。300キロの闇の中で、答えを聞かせろ」"],
        "winLines": ["零奈「……私が前を譲る日が来るとはな」", "零奈「……今度、大黒の売店でクレープ、奢らせてくれ」"],
        "loseLines": ["零奈「……まだ、Rの壁は高いぞ」"],
    },
    {
        "episode": 8, "title": "湾岸300km/hの銀翼GTR", "subtitle": "MOST WANTED SILVER",
        "rivalCharId": "char_ep08", "rivalName": "レオナ・ヴェーバー", "rivalTitle": "銀青のGTエース",
        "rivalCarId": "bmw_m3_gtr_e46", "rivalColor": "#D5DCE4", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 700,
        "introLines": ["レオナ「噂のヒロインか。銀と青のGTRが相手をしてやろう」", "凛「うわぁ……ギア鳴りの音がすごくカッコいい！」", "レオナ「正々堂々、湾岸線の一本勝負だ。ついて来い！」"],
        "winLines": ["レオナ「クッ……見事な走りだ、凛。お前を最高のライバルと認めよう」"],
        "loseLines": ["レオナ「伝説の銀翼は伊達ではないぞ。いつでも再戦を受けよう」"],
    },
    {
        "episode": 9, "title": "首都高の魔王・白銀のRZ", "subtitle": "MONSTER 2JZ",
        "rivalCharId": "char_ep09", "rivalName": "神崎 竜姫", "rivalTitle": "ベイエリアのお姉さま",
        "rivalCarId": "toyota_supra_jza80", "rivalColor": "#DCE0E5", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 740,
        "introLines": ["竜姫「やっほー凛ちゃん♪ ここまで来たかぁ、お姉さん嬉しいな！」", "凛「竜姫さん！800馬力のRZ、本気で攻略してみせます！」", "竜姫「その意気っ！ここからは車体が浮き始める領域、楽しみな〜？」"],
        "winLines": ["竜姫「あっはは、完敗っ！成長早すぎだよ〜、もう！」", "竜姫「この先の頂点、あんたならきっと届くよ！」"],
        "loseLines": ["竜姫「まだまだお姉さんの背中、デカいでしょ〜？」"],
    },
    {
        "episode": 10, "title": "深紅のツインターボ神話", "subtitle": "SCARLET WEDGE",
        "rivalCharId": "char_ep10", "rivalName": "鳳 紅羽", "rivalTitle": "真紅のミッドナイト・ディーヴァ",
        "rivalCarId": "ferrari_f40", "rivalColor": "#D40E1A", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 780,
        "introLines": ["紅羽「うふふ、可愛らしい子ね。320キロの闇が怖くないのかしら？」", "凛「あ……！雑誌のモデルの紅羽さん！？SF-40に乗ってたんだ……！」", "紅羽「内緒よ？さあ、赤い楔形と踊りましょう？」"],
        "winLines": ["紅羽「……素敵。あなたの輝きに、今夜は負けちゃったわ」"],
        "loseLines": ["紅羽「まだ少し早かったわね。また夜の湾岸で会いましょう？」"],
    },
    {
        "episode": 11, "title": "モデナの特別注文ボクサー", "subtitle": "ONE-OFF TRIBUTO",
        "rivalCharId": "char_ep11", "rivalName": "エリカ・クラプティ", "rivalTitle": "赤黒の優雅なお嬢様",
        "rivalCarId": "ferrari_sp12_ec", "rivalColor": "#CE111B", "courseId": "C1Outer", "difficulty": 2, "targetPs": 810,
        "introLines": ["エリカ「ごきげんよう、凛さん。赤と黒のSP-12EC、お似合いでして？」", "凛「とっても上品で綺麗な車……！私も負けないくらい綺麗に走りたい！」", "エリカ「ふふ、それでは夜のセッション、開演いたしますわね♪」"],
        "winLines": ["エリカ「ワンダフル！最高のアンコールをありがとう、凛さん！」"],
        "loseLines": ["エリカ「リズムが少し乱れてしまいましたわね。次の曲でまた♪」"],
    },
    {
        "episode": 12, "title": "零時の最高速女帝", "subtitle": "FINAL MIDNIGHT CROWN",
        "rivalCharId": "char_ep12", "rivalName": "朝倉 魅音", "rivalTitle": "首都高・零時の女帝",
        "rivalCarId": "ferrari_f80", "rivalColor": "#C90F1A", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 840,
        "introLines": ["魅音「よく辿り着いたわね、凛。すべてのライバルを越えて」", "凛「魅音さん……！漆黒のバイザーノーズ、すごい迫力……！」", "魅音「さあ、今夜――“最高速の王冠”を賭けた最後の舞を始めましょう！」"],
        "winLines": ["魅音「……ふふ、素晴らしい。あなたこそが、真のミッドナイト・クイーンね」", "凛「やったーっ！！みんないっしょに走ってくれて、ほんとにありがとうっ！」", "魅音「夜はまだまだこれからよ。いつでもまた、首都高で会いましょう」"],
        "loseLines": ["魅音「女帝の座は、まだ渡せないわ。再び仕上げて挑んでいらっしゃい」"],
    },
]


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    cars = []
    for row in CAR_SPECS:
        cid, make, name, code, dt, eng, asp, ps, tq, wt, redline, gears, v0, v1, v2, col, lore = row
        pal = PALETTE_SETS["AE86"] if cid == "toyota_levin_ae86" else (
            PALETTE_SETS["DMC"] if cid == "dmc_delorean_dmc12" else (
                PALETTE_SETS["GTR"] if cid == "bmw_m3_gtr_e46" else PALETTE_SETS["DEFAULT"]
            )
        )
        cars.append({
            "id": cid, "make": make, "name": name, "code": code, "drivetrain": dt,
            "engineProfile": eng, "aspiration": asp, "stockPs": ps, "stockTorqueKgm": tq,
            "weightKg": wt, "redlineRpm": redline, "gears": gears,
            "topSpeedStockKmh": v0, "topSpeedStreetKmh": v1, "topSpeedMaxKmh": v2,
            "defaultColor": col,
            "palette": [col] + [c for c in pal if c.lower() != col.lower()][:6],
            "lore": lore,
        })

    with open(os.path.join(DATA_DIR, "cars_database.json"), "w", encoding="utf-8") as f:
        json.dump({"cars": cars}, f, ensure_ascii=False, indent=2)

    with open(os.path.join(DATA_DIR, "characters_database.json"), "w", encoding="utf-8") as f:
        json.dump({"characters": CHARACTERS}, f, ensure_ascii=False, indent=2)

    with open(os.path.join(DATA_DIR, "story_episodes.json"), "w", encoding="utf-8") as f:
        json.dump({"episodes": STORY_EPISODES}, f, ensure_ascii=False, indent=2)

    print(f"[WGMT-DATA] cars={len(cars)} chars={len(CHARACTERS)} episodes={len(STORY_EPISODES)}")


if __name__ == "__main__":
    main()
