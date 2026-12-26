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
        "id": "char_protagonist", "name": "天宮 凛", "title": "ちびっこ夜明けヒロイン", "carId": "nissan_skyline_r34",
        "themeColor": "#33C8FF", "age": "14", "personality": "おっきな袖がかわいい元気っ娘ルーキー",
        "bio": "星ピンとぶかぶかジャケットがトレードマークのちっちゃな主人公。シートにクッション敷いて首都高のてっぺんを目指すよ！",
        "quoteStart": "「えへへっ、今夜もぜんかいでぶっとばすよーっ！」",
        "quoteOvertake": "「やったー！ぬけちゃった〜♪ まだまだふんじゃうよ！」",
        "quoteHighSpeed": "「きゃーっ！300キロとっぱー！目がきらきらしちゃう〜！」",
    },
    {
        "id": "char_ep01", "name": "藤咲 拓海奈", "title": "ねむねむパンダちゃん", "carId": "toyota_levin_ae86",
        "themeColor": "#E6ECF2", "age": "13", "personality": "マイペース＆ねぼすけ天然ちゃん",
        "bio": "ぶかぶかのパンダパーカーが大好きなちっちゃな少女。あくびしながら深夜のC1をぴったんこラインで走っちゃう。",
        "quoteStart": "「ふぁ……まだねむいけど、ぱんださんと一本あそぼ〜」",
        "quoteOvertake": "「あ、みちがあいてたから、するっとはいっちゃった……」",
        "quoteHighSpeed": "「わぁ……はちろく、ぷるぷるしてる……たのしーね」",
    },
    {
        "id": "char_ep02", "name": "高嶺 涼香", "title": "おりこう白いりぼんっ娘", "carId": "mazda_rx7_fc3s",
        "themeColor": "#B8D8FF", "age": "14", "personality": "まじめ＆照れ屋ないもうと想い",
        "bio": "おおきな白いりぼんと萌え袖カーデが似合う小柄な優等生。ノートに書いたライン通りにFCをすいっと操るよ。",
        "quoteStart": "「え、えっと……わたしのけいさん、みててくれる？」",
        "quoteOvertake": "「やった、よみどおりだよ……つぎのカーブもがんばるっ」",
        "quoteHighSpeed": "「ひゃっ……300キロのかぜ、すごくきれいだよぉ……」",
    },
    {
        "id": "char_ep03", "name": "高嶺 啓奈", "title": "ツインドリルなきいろっ娘", "carId": "mazda_rx7_fd3s",
        "themeColor": "#FFD23A", "age": "13", "personality": "ツンデレ・まけんきMAXちびお嬢様",
        "bio": "くるくるツインドリルと赤いりぼんがキュートな妹ちゃん。「べ、べつにアンタのことほめてなんかないんだからねっ！」",
        "quoteStart": "「おねえちゃんに勝ったくらいで、いいきにならないでよねっ！」",
        "quoteOvertake": "「ふふん♪ わたしのきいろいFD、おいかけられるかな〜？」",
        "quoteHighSpeed": "「ひゃぅっ！はやっ、はやいよぉ……でもきもちいいっ！」",
    },
    {
        "id": "char_ep04", "name": "六連星 蒼依", "title": "げんきいっぱいボクサーちゃん", "carId": "subaru_impreza_gc8",
        "themeColor": "#2D7BFF", "age": "14", "personality": "いつも笑顔のわんこ系げんきっ娘",
        "bio": "星のかみどめとぶかぶかブルーパーカーがチャームポイント。GC-8のどっかんターボでぴょーんと飛び出すよ！",
        "quoteStart": "「ボクサーおん全開っ！いっくよーっ、おー！」",
        "quoteOvertake": "「えへへー！四駆のだっしゅ、ばっちりきまったー！」",
        "quoteHighSpeed": "「300キロでもぴたーってはりつくから、こわくないよっ！」",
    },
    {
        "id": "char_ep05", "name": "クラウディア・ロッシ", "title": "ベレー帽のあかいおひめさま", "carId": "alfa_155_v6_ti",
        "themeColor": "#FF3B45", "age": "14", "personality": "ぴょんぴょん元気なおにんぎょうお嬢様",
        "bio": "トリコロールりぼんのベレー帽がとびきり可愛いミラノっ娘。ちっちゃい体で11,500回転のV6をるんるん響かせるよ。",
        "quoteStart": "「ちゃおーっ！まっかな155、かわいいでしょ〜？」",
        "quoteOvertake": "「えっへん！イタリアのおひめさま、とおらせていただきまーす！」",
        "quoteHighSpeed": "「わーいっ！かぜといっしょにおどってるみたいっ！」",
    },
    {
        "id": "char_ep06", "name": "時任 未来", "title": "まるめがねのちびはつめいっ娘", "carId": "dmc_delorean_dmc12",
        "themeColor": "#A7C8E8", "age": "13", "personality": "きゃぴきゃぴ天才ちびはかせ",
        "bio": "おっきなまるめがねと白衣のすそがぱたぱた可愛い三つ編みっ娘。きらきらステンレスのDM-12で湾岸じっけん中！",
        "quoteStart": "「ぴぴぴっ！はかせ、300キロじっけんスタートだよーっ！」",
        "quoteOvertake": "「わーい！じくうがびよーんってのびちゃうかも〜！」",
        "quoteHighSpeed": "「けいそくふのーっ！りんちゃん、だいせいこうだよー！」",
    },
    {
        "id": "char_ep07", "name": "黒羽 零奈", "title": "ねこみみヘッドホンの無口っ娘", "carId": "nissan_skyline_r34",
        "themeColor": "#3A8BFF", "age": "14", "personality": "くーでれ＆あまいクレープだいすき",
        "bio": "白銀ボブに光る水色のねこみみヘッドホンが可愛いちっちゃな少女。ぼそっとしゃべるけどBN-34はびっくりするほど速い。",
        "quoteStart": "「……いくよ。わたしのBN-34、ぜったいゆずらない」",
        "quoteOvertake": "「……おそいよ。もっとアクセル、ふみこんで」",
        "quoteHighSpeed": "「……ん。かぜ、きらきらして……ちょっとだけ、すき」",
    },
    {
        "id": "char_ep08", "name": "レオナ・ヴェーバー", "title": "あお×しろりぼんの小騎士っ娘", "carId": "bmw_m3_gtr_e46",
        "themeColor": "#63B0FF", "age": "14", "personality": "まじめ＆ちょっとはずかしがりなエース",
        "bio": "銀のショートヘアにカチューシャりぼんが似合う小柄なドイツっ娘。Mカラーのぶかぶかジャケットで真っ向勝負！",
        "quoteStart": "「ぜんりょくでいくよ！あおいストライプ、みせてあげるっ」",
        "quoteOvertake": "「これがGTマシンのかそくだよ！ついてきてね！」",
        "quoteHighSpeed": "「す、すごいスピード……！むねがどきどきするよ、りん！」",
    },
    {
        "id": "char_ep09", "name": "神崎 竜姫", "title": "ぴんくツインテの小悪魔っ娘", "carId": "toyota_supra_jza80",
        "themeColor": "#FF80C0", "age": "13", "personality": "あまえんぼ＆いたずらっこな800馬力使い",
        "bio": "いちゴミルク色の高めツインテールとハートピンがキュートな少女。800PSのRZでぴょーんとぶっ飛ぶよ！",
        "quoteStart": "「やっほー♪ おっきなRZで、りんちゃんのことおいこしちゃうぞ〜」",
        "quoteOvertake": "「えへへーっ、ひっかかったね！まだまだまけないもん！」",
        "quoteHighSpeed": "「きゃーっ！320キロ、くるまがふわってしちゃうよー！」",
    },
    {
        "id": "char_ep10", "name": "鳳 紅羽", "title": "ゴスロリりぼんの深紅ちゃん", "carId": "ferrari_f40",
        "themeColor": "#FF2E54", "age": "14", "personality": "おにんぎょうみたいに高飛車でかわいい",
        "bio": "くろレースりぼんと深紅フリルドレスをまとったちっちゃなディーヴァ。まっかなSF-40でツインターボを響かせるよ。",
        "quoteStart": "「こんやのワンガン、わたしのまっかなドレスとおどりましょ？」",
        "quoteOvertake": "「えっへん！あかいテールランプ、みとれていいのよ〜？」",
        "quoteHighSpeed": "「きゃっ……このかぜ、リボンがとんでっちゃいそうっ！」",
    },
    {
        "id": "char_ep11", "name": "エリカ・クラプティ", "title": "むらさき蝶々りぼんの夢見っ娘", "carId": "ferrari_sp12_ec",
        "themeColor": "#FF5638", "age": "13", "personality": "ほんわかゴスロリ＆ちょっと中二病かわいい",
        "bio": "おおきな蝶々りぼんとフリルのお袖が愛らしいくろ髪少女。特別仕立てのSP-12ECに「やみの翼」って名前をつけてるよ。",
        "quoteStart": "「くっくっく……こよい、やみのつばさがめざめる……えへっ♪」",
        "quoteOvertake": "「ほ、ほらみたかー！しんくのせんこう、とめられまいっ」",
        "quoteHighSpeed": "「ひゃぁぁ……！やみのかぜ、ちょっとはやすぎるぅ……！」",
    },
    {
        "id": "char_ep12", "name": "朝倉 魅音", "title": "湾岸のちっちゃな王女さま", "carId": "ferrari_f80",
        "themeColor": "#BA55FF", "age": "14", "personality": "きらきら笑顔の小さなキング・オブ・ワンガン",
        "bio": "ちっちゃな金の王冠ピンと桜白のロングヘアがまぶしい最終ボスのちび王女さま。最強SF-80でみんなの夢を乗せて走るよ！",
        "quoteStart": "「よくここまでこれたね、りんっ！さいごのナイトパレード、はじめよっか♪」",
        "quoteOvertake": "「えへっ♪ まだまだわたしのせなか、おいこさせないよー！」",
        "quoteHighSpeed": "「わぁ……っ！よぞらがおほしさまみたいに流れてく……だいすきっ！」",
    },
]

STORY_EPISODES = [
    {
        "episode": 1, "title": "環状線の白黒ハチロク", "subtitle": "ECHO OF THE PANDA",
        "rivalCharId": "char_ep01", "rivalName": "藤咲 拓海奈", "rivalTitle": "ねむねむパンダちゃん",
        "rivalCarId": "toyota_levin_ae86", "rivalColor": "#F2F2F0", "courseId": "C1Inner", "difficulty": 0, "targetPs": 260,
        "introLines": ["拓海奈「ふぁ……まだねむいけど、C1のかぜはきもちいいね〜」", "凛「あっ！パンダパーカーのかわいいハチロクっ！しょうぶしよっ！」", "拓海奈「……いいよ。えへへ、はちろくのせなか、ちゃんとついてきてね」"],
        "winLines": ["拓海奈「……ふあぁ、すごいね。まけちゃったぁ」", "凛「やったーっ！でもコーナーのまわりかた、すっごくはやかったよ！」", "拓海奈「えへへ、ありがと。つぎはりぼんのふたりがまってるよ〜」"],
        "loseLines": ["拓海奈「ん……まだわたしのぱんださんのほうが、ちょっとはやかったみたい」"],
    },
    {
        "episode": 2, "title": "箱根から来た白い彗星", "subtitle": "THEORIST'S FC",
        "rivalCharId": "char_ep02", "rivalName": "高嶺 涼香", "rivalTitle": "おりこう白いりぼんっ娘",
        "rivalCarId": "mazda_rx7_fc3s", "rivalColor": "#ECEFF4", "courseId": "C1Inner", "difficulty": 0, "targetPs": 340,
        "introLines": ["涼香「あ、拓海奈ちゃんにかったってこ、きみだよね……？」", "凛「わぁ、おおきな白いりぼんとカーディガン、すっごくかわいい〜！」", "涼香「え、えへっ、ありがとう……でも、FCのけいさんはまけないよっ！」"],
        "winLines": ["涼香「うぅ……わたしのノート、まだかきなおさなきゃ……」", "涼香「えっと、いもうとの啓奈ちゃん……きいろいFDでちょーはやいから気をつけてね？」"],
        "loseLines": ["涼香「あわてないで、コーナーのでぐちをみながらふんでみてねっ」"],
    },
    {
        "episode": 3, "title": "黄金のロータリー・ガール", "subtitle": "CANARY IN THE NIGHT",
        "rivalCharId": "char_ep03", "rivalName": "高嶺 啓奈", "rivalTitle": "ツインドリルなきいろっ娘",
        "rivalCarId": "mazda_rx7_fd3s", "rivalColor": "#F2C21A", "courseId": "C1Outer", "difficulty": 0, "targetPs": 420,
        "introLines": ["啓奈「ちょっとアンタ！おねえちゃんに勝ったからって、いいきにならないでよね！」", "凛「きゃーっ！ツインドリルもきいろいFDもぴかぴかでかわいい〜！」", "啓奈「っ、か、かわいいとかいうなーっ！C1外回り、しょうぶなんだから！」"],
        "winLines": ["啓奈「うぅ……くそっ！まけちゃったぁ……！」", "啓奈「……でも、ちょっとたのしかったかも。べ、べつにアンタのことみとめたわけじゃないからね！」"],
        "loseLines": ["啓奈「ふふん♪ わたしのFDのかわいさとはやさ、おもいしった？」"],
    },
    {
        "episode": 4, "title": "六連星の蒼き覚醒", "subtitle": "BLUE BOXER THUNDER",
        "rivalCharId": "char_ep04", "rivalName": "六連星 蒼依", "rivalTitle": "げんきいっぱいボクサーちゃん",
        "rivalCarId": "subaru_impreza_gc8", "rivalColor": "#1248B8", "courseId": "C1Outer", "difficulty": 1, "targetPs": 480,
        "introLines": ["蒼依「ヤッホーりんちゃん！ボクサーのおと、きいてってー！」", "凛「星のかみどめとブルーのパーカー、おそろいみたいでかわいいね！」", "蒼依「えへへっ！じゃあ四駆のだっしゅ、びゅーんとみせちゃうよー！」"],
        "winLines": ["蒼依「わーお、まいったー！すっごくわくわくしたよー！」", "蒼依「こんどはひろーい湾岸でもいっしょにぴゅーって走ろうねっ！」"],
        "loseLines": ["蒼依「えっへん！ボクサー四駆のだっしゅ、すっごいでしょー！」"],
    },
    {
        "episode": 5, "title": "DTMの赤い刺客", "subtitle": "MILANO SCUDETTO",
        "rivalCharId": "char_ep05", "rivalName": "クラウディア・ロッシ", "rivalTitle": "ベレー帽のあかいおひめさま",
        "rivalCarId": "alfa_155_v6_ti", "rivalColor": "#CC151D", "courseId": "C1Inner", "difficulty": 1, "targetPs": 540,
        "introLines": ["クラウディア「ちゃおーっ、りんちゃん！まっかな155、かわいーでしょ？」", "凛「わぁっ、おにんぎょうさんみたいなベレー帽っ！ウイングもすごいね！」", "クラウディア「えっへん！11,500回転のおと、いちばんちかくできかせてあげるー！」"],
        "winLines": ["クラウディア「ぱちぱちーっ！りんちゃん、すっごくはやかったよ〜！」", "クラウディア「こんどケーキいっしょにたべよっか！」"],
        "loseLines": ["クラウディア「ふふーん♪ イタリアのまっかなマシン、つよかったでしょ？」"],
    },
    {
        "episode": 6, "title": "ステンレスの時空翼", "subtitle": "88 MPH TO 300 KM/H",
        "rivalCharId": "char_ep06", "rivalName": "時任 未来", "rivalTitle": "まるめがねのちびはつめいっ娘",
        "rivalCarId": "dmc_delorean_dmc12", "rivalColor": "#BFC6CC", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 580,
        "introLines": ["未来「ぴこんっ！はっけん！ねえねえりんちゃん、じっけんしよー！」", "凛「おっきな白衣とまるめがねかわいい〜！ぴかぴかマシンだー！」", "未来「88マイルじゃぜんぜんたりないもんっ！300キロでぴゅーんってとぶよー！」"],
        "winLines": ["未来「きゃっほーっ！すっごいデータとれたよー！ありがとうっ！」", "未来「りんちゃん、みらいのちょーゆーめいじんになっちゃうかもね！」"],
        "loseLines": ["未来「てへぺろっ♪ はかせのDM-12、ぴかぴかで速いでしょ〜？」"],
    },
    {
        "episode": 7, "title": "Rの系譜・漆黒の怪鳥", "subtitle": "SPEC-N OVERDRIVE",
        "rivalCharId": "char_ep07", "rivalName": "黒羽 零奈", "rivalTitle": "ねこみみヘッドホンの無口っ娘",
        "rivalCarId": "nissan_skyline_r34", "rivalColor": "#0C66D4", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 640,
        "introLines": ["零奈「……ん。わたしにチャレンジするの、きみだけかも」", "凛「光るねこみみヘッドホン、すっごいかわいいー！よろしくねっ！」", "零奈「……っ、な、なでるな。300キロで、こたえをみせて」"],
        "winLines": ["零奈「……わたしが、まえをゆずるなんて」", "零奈「……こんど、大黒PAのいちごクレープ、いっしょにたべよ」"],
        "loseLines": ["零奈「……まだ、BN-34のかべはたかいよ」"],
    },
    {
        "episode": 8, "title": "湾岸300km/hの銀翼GTR", "subtitle": "MOST WANTED SILVER",
        "rivalCharId": "char_ep08", "rivalName": "レオナ・ヴェーバー", "rivalTitle": "あお×しろりぼんの小騎士っ娘",
        "rivalCarId": "bmw_m3_gtr_e46", "rivalColor": "#D5DCE4", "courseId": "WanganBayshore", "difficulty": 1, "targetPs": 700,
        "introLines": ["レオナ「う、うわさのりんちゃんだねっ！銀×青GTRが相手をするよ！」", "凛「ぶかぶかのレーシングジャケット、めっちゃにあってる〜！」", "レオナ「えへっ……う、うんっ、湾岸線でせいせいどうどう、しょうぶだ！」"],
        "winLines": ["レオナ「うぅ……ま、まけたぁ！でも、さいこうのライバルだよ、りん！」"],
        "loseLines": ["レオナ「ふふんっ、ぎんいろのGTRはつよいんだよ！またあそぼ？」"],
    },
    {
        "episode": 9, "title": "首都高の魔王・白銀のRZ", "subtitle": "MONSTER 2JZ",
        "rivalCharId": "char_ep09", "rivalName": "神崎 竜姫", "rivalTitle": "ぴんくツインテの小悪魔っ娘",
        "rivalCarId": "toyota_supra_jza80", "rivalColor": "#DCE0E5", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 740,
        "introLines": ["竜姫「やっほーりんちゃん♪ ぴんくツインテの竜姫だよ〜！」", "凛「えーっ、ちっちゃくてかわいい子が800馬力のRZなのー！？」", "竜姫「えへへっ、油断しちゃだめだよ〜！びゅーんっていっちゃうもん！」"],
        "winLines": ["竜姫「あーっ、まけたーっ！りんちゃんつよすぎだよぉ、もぅ！」", "竜姫「このさきの王女さまにも、ぜったい勝てるよっ！」"],
        "loseLines": ["竜姫「えっへん！ちっちゃくても800馬力はすっごいでしょ〜？」"],
    },
    {
        "episode": 10, "title": "深紅のツインターボ神話", "subtitle": "SCARLET WEDGE",
        "rivalCharId": "char_ep10", "rivalName": "鳳 紅羽", "rivalTitle": "ゴスロリりぼんの深紅ちゃん",
        "rivalCarId": "ferrari_f40", "rivalColor": "#D40E1A", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 780,
        "introLines": ["紅羽「ふふん♪ 320キロのよる、こわくないかしら？」", "凛「くろレースのゴスロリドレスに、まっかなSF-40だーっ！」", "紅羽「かわいいだけじゃないんだから！いっしょにおどりましょ？」"],
        "winLines": ["紅羽「……むぅ、まけちゃった。でも、りんちゃんの笑顔、きらきらで素敵ね！」"],
        "loseLines": ["紅羽「ふふっ、まだまだわたしの方がはやいみたいね♪」"],
    },
    {
        "episode": 11, "title": "モデナの特別注文ボクサー", "subtitle": "ONE-OFF TRIBUTO",
        "rivalCharId": "char_ep11", "rivalName": "エリカ・クラプティ", "rivalTitle": "むらさき蝶々りぼんの夢見っ娘",
        "rivalCarId": "ferrari_sp12_ec", "rivalColor": "#CE111B", "courseId": "C1Outer", "difficulty": 2, "targetPs": 810,
        "introLines": ["エリカ「くっくっく……こよいのチャレンジャーはきみか……あっ、こ、こんにちわっ！」", "凛「蝶々りぼんがゆれてすっごく可愛い〜！SP-12ECかっこいい！」", "エリカ「そ、そうかな……えへっ、じゃあ『やみのつばさ』、はっしーんっ！」"],
        "winLines": ["エリカ「うぅ……ふういんがやぶられた……すごかったよ、りんちゃん！」"],
        "loseLines": ["エリカ「えっへん！やみのちからは、伊達じゃないんだからっ！」"],
    },
    {
        "episode": 12, "title": "零時の最高速女帝", "subtitle": "FINAL MIDNIGHT CROWN",
        "rivalCharId": "char_ep12", "rivalName": "朝倉 魅音", "rivalTitle": "湾岸のちっちゃな王女さま",
        "rivalCarId": "ferrari_f80", "rivalColor": "#C90F1A", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 840,
        "introLines": ["魅音「よくここまでこれたね、りんっ！みんなのきらきらをあつめて！」", "凛「王冠ピンがまぶしい〜！SF-80、すごいオーラだよっ！」", "魅音「さぁっ！よぞらのてっぺんで、いちばんたのしいパレードをはじめよーっ！」"],
        "winLines": ["魅音「……えへへ、やったねりん！きみこそが、湾岸のあたらしい王女さまっ！」", "凛「わーいっ！！みんないっしょに走ってくれて、ありちゃんっ！」", "魅音「これからもずっと、なかよく首都高で走ろうねっ！」"],
        "loseLines": ["魅音「えっへん♪ 王冠はまだまだわたしのだよっ！またいつでもきてね！」"],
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
