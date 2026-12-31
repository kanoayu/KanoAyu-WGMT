"""Build cars_database.json (33 vehicles), characters_database.json (13 anime girls),
and story_episodes.json (13 episodes x 13 partner scripts = 169 scenarios incl. mirror matches!)."""

import json
import os
from typing import Dict, Any, List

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

CHARACTERS: List[Dict[str, Any]] = [
    {
        "id": "char_protagonist", "name": "天宮 凛", "shortName": "凛",
        "title": "ちびっこ夜明けヒロイン", "carId": "nissan_skyline_r34",
        "themeColor": "#33C8FF", "age": "14", "personality": "おっきな袖がかわいい元気っ娘ルーキー",
        "bio": "星ピンとぶかぶかジャケットがトレードマークのちっちゃな主人公。シートにクッション敷いて首都高のてっぺんを目指すよ！",
        "quoteStart": "「えへへっ、今夜もぜんかいでぶっとばすよーっ！」",
        "quoteOvertake": "「やったー！ぬけちゃった〜♪ まだまだふんじゃうよ！」",
        "quoteHighSpeed": "「きゃーっ！300キロとっぱー！目がきらきらしちゃう〜！」",
    },
    {
        "id": "char_ep01", "name": "藤咲 拓海奈", "shortName": "拓海奈",
        "title": "ねむねむパンダちゃん", "carId": "toyota_levin_ae86",
        "themeColor": "#E6ECF2", "age": "13", "personality": "マイペース＆ねぼすけ天然ちゃん",
        "bio": "ぶかぶかのパンダパーカーが大好きなちっちゃな少女。あくびしながら深夜のC1をぴったんこラインで走っちゃう。",
        "quoteStart": "「ふぁ……まだねむいけど、ぱんださんと一本あそぼ〜」",
        "quoteOvertake": "「あ、みちがあいてたから、するっとはいっちゃった……」",
        "quoteHighSpeed": "「わぁ……はちろく、ぷるぷるしてる……たのしーね」",
    },
    {
        "id": "char_ep02", "name": "高嶺 涼香", "shortName": "涼香",
        "title": "おりこう白いりぼんっ娘", "carId": "mazda_rx7_fc3s",
        "themeColor": "#B8D8FF", "age": "14", "personality": "まじめ＆照れ屋ないもうと想い",
        "bio": "おおきな白いりぼんと萌え袖カーデが似合う小柄な優等生。ノートに書いたライン通りにFCをすいっと操るよ。",
        "quoteStart": "「え、えっと……わたしのけいさん、みててくれる？」",
        "quoteOvertake": "「やった、よみどおりだよ……つぎのカーブもがんばるっ」",
        "quoteHighSpeed": "「ひゃっ……300キロのかぜ、すごくきれいだよぉ……」",
    },
    {
        "id": "char_ep03", "name": "高嶺 啓奈", "shortName": "啓奈",
        "title": "ツインドリルなきいろっ娘", "carId": "mazda_rx7_fd3s",
        "themeColor": "#FFD23A", "age": "13", "personality": "ツンデレ・まけんきMAXちびお嬢様",
        "bio": "くるくるツインドリルと赤いりぼんがキュートな妹ちゃん。「べ、べつにアンタのことほめてなんかないんだからねっ！」",
        "quoteStart": "「おねえちゃんに勝ったくらいで、いいきにならないでよねっ！」",
        "quoteOvertake": "「ふふん♪ わたしのきいろいFD、おいかけられるかな〜？」",
        "quoteHighSpeed": "「ひゃぅっ！はやっ、はやいよぉ……でもきもちいいっ！」",
    },
    {
        "id": "char_ep04", "name": "六連星 蒼依", "shortName": "蒼依",
        "title": "げんきいっぱいボクサーちゃん", "carId": "subaru_impreza_gc8",
        "themeColor": "#2D7BFF", "age": "14", "personality": "いつも笑顔のわんこ系げんきっ娘",
        "bio": "星のかみどめとぶかぶかブルーパーカーがチャームポイント。GC-8のどっかんターボでぴょーんと飛び出すよ！",
        "quoteStart": "「ボクサーおん全開っ！いっくよーっ、おー！」",
        "quoteOvertake": "「えへへー！四駆のだっしゅ、ばっちりきまったー！」",
        "quoteHighSpeed": "「300キロでもぴたーってはりつくから、こわくないよっ！」",
    },
    {
        "id": "char_ep05", "name": "クラウディア・ロッシ", "shortName": "クラウディア",
        "title": "ベレー帽のあかいおひめさま", "carId": "alfa_155_v6_ti",
        "themeColor": "#FF3B45", "age": "14", "personality": "ぴょんぴょん元気なおにんぎょうお嬢様",
        "bio": "トリコロールりぼんのベレー帽がとびきり可愛いミラノっ娘。ちっちゃい体で11,500回転のV6をるんるん響かせるよ。",
        "quoteStart": "「ちゃおーっ！まっかな155、かわいいでしょ〜？」",
        "quoteOvertake": "「えっへん！イタリアのおひめさま、とおらせていただきまーす！」",
        "quoteHighSpeed": "「わーいっ！かぜといっしょにおどってるみたいっ！」",
    },
    {
        "id": "char_ep06", "name": "時任 未来", "shortName": "未来",
        "title": "まるめがねのちびはつめいっ娘", "carId": "dmc_delorean_dmc12",
        "themeColor": "#A7C8E8", "age": "13", "personality": "きゃぴきゃぴ天才ちびはかせ",
        "bio": "おっきなまるめがねと白衣のすそがぱたぱた可愛い三つ編みっ娘。きらきらステンレスのDM-12で湾岸じっけん中！",
        "quoteStart": "「ぴぴぴっ！はかせ、300キロじっけんスタートだよーっ！」",
        "quoteOvertake": "「わーい！じくうがびよーんってのびちゃうかも〜！」",
        "quoteHighSpeed": "「けいそくふのーっ！はかせの実験、だいせいこうだよー！」",
    },
    {
        "id": "char_ep07", "name": "黒羽 零奈", "shortName": "零奈",
        "title": "ねこみみヘッドホンの無口っ娘", "carId": "nissan_skyline_r34",
        "themeColor": "#3A8BFF", "age": "14", "personality": "くーでれ＆あまいクレープだいすき",
        "bio": "白銀ボブに光る水色のねこみみヘッドホンが可愛いちっちゃな少女。ぼそっとしゃべるけどBN-34はびっくりするほど速い。",
        "quoteStart": "「……いくよ。わたしのBN-34、ぜったいゆずらない」",
        "quoteOvertake": "「……おそいよ。もっとアクセル、ふみこんで」",
        "quoteHighSpeed": "「……ん。かぜ、きらきらして……ちょっとだけ、すき」",
    },
    {
        "id": "char_ep08", "name": "レオナ・ヴェーバー", "shortName": "レオナ",
        "title": "あお×しろりぼんの小騎士っ娘", "carId": "bmw_m3_gtr_e46",
        "themeColor": "#63B0FF", "age": "14", "personality": "まじめ＆ちょっとはずかしがりなエース",
        "bio": "銀のショートヘアにカチューシャりぼんが似合う小柄なドイツっ娘。Mカラーのぶかぶかジャケットで真っ向勝負！",
        "quoteStart": "「ぜんりょくでいくよ！あおいストライプ、みせてあげるっ」",
        "quoteOvertake": "「これがGTマシンのかそくだよ！ついてきてね！」",
        "quoteHighSpeed": "「す、すごいスピード……！むねがどきどきするよっ！」",
    },
    {
        "id": "char_ep09", "name": "神崎 竜姫", "shortName": "竜姫",
        "title": "ぴんくツインテの小悪魔っ娘", "carId": "toyota_supra_jza80",
        "themeColor": "#FF80C0", "age": "13", "personality": "あまえんぼ＆いたずらっこな800馬力使い",
        "bio": "いちゴミルク色の高めツインテールとハートピンがキュートな少女。800PSのRZでぴょーんとぶっ飛ぶよ！",
        "quoteStart": "「やっほー♪ 800馬力の本気、たっぷりみせちゃうぞ〜！」",
        "quoteOvertake": "「えへへーっ、ひっかかったね！まだまだまけないもん！」",
        "quoteHighSpeed": "「きゃーっ！320キロ、くるまがふわってしちゃうよー！」",
    },
    {
        "id": "char_ep10", "name": "鳳 紅羽", "shortName": "紅羽",
        "title": "ゴスロリりぼんの深紅ちゃん", "carId": "ferrari_f40",
        "themeColor": "#FF2E54", "age": "14", "personality": "おにんぎょうみたいに高飛車でかわいい",
        "bio": "くろレースりぼんと深紅フリルドレスをまとったちっちゃなディーヴァ。まっかなSF-40でツインターボを響かせるよ。",
        "quoteStart": "「こんやのワンガン、わたしのまっかなドレスとおどりましょ？」",
        "quoteOvertake": "「えっへん！あかいテールランプ、みとれていいのよ〜？」",
        "quoteHighSpeed": "「きゃっ……このかぜ、リボンがとんでっちゃいそうっ！」",
    },
    {
        "id": "char_ep11", "name": "エリカ・クラプティ", "shortName": "エリカ",
        "title": "むらさき蝶々りぼんの夢見っ娘", "carId": "ferrari_sp12_ec",
        "themeColor": "#FF5638", "age": "13", "personality": "ほんわかゴスロリ＆ちょっと中二病かわいい",
        "bio": "おおきな蝶々りぼんとフリルのお袖が愛らしいくろ髪少女。特別仕立てのSP-12ECに「やみの翼」って名前をつけてるよ。",
        "quoteStart": "「くっくっく……こよい、やみのつばさがめざめる……えへっ♪」",
        "quoteOvertake": "「ほ、ほらみたかー！しんくのせんこう、とめられまいっ」",
        "quoteHighSpeed": "「ひゃぁぁ……！やみのかぜ、ちょっとはやすぎるぅ……！」",
    },
    {
        "id": "char_ep12", "name": "朝倉 魅音", "shortName": "魅音",
        "title": "湾岸のちっちゃな王女さま", "carId": "ferrari_f80",
        "themeColor": "#BA55FF", "age": "14", "personality": "きらきら笑顔の小さなキング・オブ・ワンガン",
        "bio": "ちっちゃな金の王冠ピンと桜白のロングヘアがまぶしい最終ボスのちび王女さま。最強SF-80でみんなの夢を乗せて走るよ！",
        "quoteStart": "「ふふっ♪ 王女さまのナイトパレード、ぜんかいではじめよっか♪」",
        "quoteOvertake": "「えへっ♪ まだまだわたしのせなか、おいこさせないよー！」",
        "quoteHighSpeed": "「わぁ……っ！よぞらがおほしさまみたいに流れてく……だいすきっ！」",
    },
]

STORY_EPISODES: List[Dict[str, Any]] = [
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
        "winLines": ["レオナ「うぅ……ま、まけたぁ！でも、さいこうのライバルだよ、りん！」", "凛「えへへ、ありがとーっ！レオナちゃんのかっこいいGTRも最高だったよ！」"],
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
        "winLines": ["紅羽「……むぅ、まけちゃった。でも、りんちゃんの笑顔、きらきらで素敵ね！」", "凛「わーい！紅羽ちゃんとのバトル、すっごくドキドキしてたのしかったよっ！」"],
        "loseLines": ["紅羽「ふふっ、まだまだわたしの方がはやいみたいね♪」"],
    },
    {
        "episode": 11, "title": "モデナの特別注文ボクサー", "subtitle": "ONE-OFF TRIBUTO",
        "rivalCharId": "char_ep11", "rivalName": "エリカ・クラプティ", "rivalTitle": "むらさき蝶々りぼんの夢見っ娘",
        "rivalCarId": "ferrari_sp12_ec", "rivalColor": "#CE111B", "courseId": "C1Outer", "difficulty": 2, "targetPs": 810,
        "introLines": ["エリカ「くっくっく……こよいのチャレンジャーはきみか……あっ、こ、こんにちわっ！」", "凛「蝶々りぼんがゆれてすっごく可愛い〜！SP-12ECかっこいい！」", "エリカ「そ、そうかな……えへっ、じゃあ『やみのつばさ』、はっしーんっ！」"],
        "winLines": ["エリカ「うぅ……ふういんがやぶられた……すごかったよ、りんちゃん！」", "凛「えへへっ！エリカちゃんのやみの翼、すっごく速くてびっくりしたよっ！」"],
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
    {
        "episode": 13, "title": "夜明けのスターライン", "subtitle": "DAWN STAR HEROINE",
        "rivalCharId": "char_protagonist", "rivalName": "天宮 凛", "rivalTitle": "ちびっこ夜明けヒロイン",
        "rivalCarId": "nissan_skyline_r34", "rivalColor": "#0C66D4", "courseId": "WanganBayshore", "difficulty": 2, "targetPs": 840,
        "introLines": ["凛「わっ、すごいオーラの子がきたー！わたしのBN-34でうけてたつよっ！」", "魅音「えへっ♪ 凛ちゃんとぜんかいで走るの、ずっとたのしみにしてたんだよっ！」", "凛「夜明けの湾岸、いちばんキラキラな勝負にしよーっ！」"],
        "winLines": ["凛「うわぁぁ、負けちゃったー！でもすっごくたのしかったよっ！」", "魅音「ぱちぱち〜♪ やっぱり凛ちゃんって最高だねっ！」"],
        "loseLines": ["凛「えっへん！今夜のスターはわたしのBN-34だよ〜！」"],
    },
]

# Distinct voice & personality profile per character for dynamic partner scenarios
PARTNER_VOICES: Dict[str, Dict[str, str]] = {
    "char_protagonist": dict(
        call="凛ちゃん", react_c1="「わぁ、夜のC1ってドキドキするね！{rv}ちゃん、よろしくっ！」",
        react_w="「おっきな湾岸だーっ！{rv}ちゃんの{code}、ぜっったい追いつくよっ！」",
        win="「やったーっ！！ぜんかいアタックだいせいこう〜♪」",
        lose="「うぅ〜、つぎこそは負けたくないよーっ！もう一回しよっ！」",
    ),
    "char_ep01": dict(
        call="拓海奈ちゃん", react_c1="「ふぁ……{rv}ちゃん、おやすみまえに一本だけしよっか〜」",
        react_w="「ん……{code}って、はやそうだね。わたしもちょっと本気だすよ〜」",
        win="「ふあぁ……勝てちゃった。{rv}ちゃん、ねむくならなかった？」",
        lose="「んぅ……ぱんださんのほうが、まだちょっとねぼすけだったかも〜」",
    ),
    "char_ep02": dict(
        call="涼香ちゃん", react_c1="「{rv}さんのライン、ノートに書いてきたんだ……よろしくおねがいしますっ！」",
        react_w="「湾岸の高速域でも、{code}の弱点はちゃんと計算してきたよっ！」",
        win="「や、やったぁ……！計算どおりに抜けたよ、ありがとうっ！」",
        lose="「うぅ……もう少し早めのブレーキが必要だったのかな……」",
    ),
    "char_ep03": dict(
        call="啓奈ちゃん", react_c1="「ふんっ！{rv}だか何だか知らないけど、あたしが一番にきまってるでしょっ！」",
        react_w="「{code}なんて、あたしの黄金の走りでブッチギリにしてあげるわよっ！」",
        win="「おーっほっほ！これが実力の差よ！……って、ちょっと楽しかったけどっ」",
        lose="「きぃぃっ！くやしいっ！次はぜっったいリベンジするんだからねっ！」",
    ),
    "char_ep04": dict(
        call="蒼依ちゃん", react_c1="「ヤッホー{rv}ちゃん！あたしのボクサーおん、きいてってー！」",
        react_w="「おーっ！{code}と湾岸バトルなんてワクワクが止まんないよーっ！」",
        win="「えっへん！四駆のだっしゅ、ばっちり決まっちゃったーっ！」",
        lose="「わーお、{rv}ちゃんはやーい！もっかい勝負してよーっ！」",
    ),
    "char_ep05": dict(
        call="クラウディア", react_c1="「ちゃおーっ、{rv}ちゃん！C1のカーブ、おどりながらぬけちゃうよ〜！」",
        react_w="「ぼんじょるの〜！{code}と湾岸パレードなんて、とってもファンタスティコっ！」",
        win="「ぱちぱちーっ！イタリアのおひめさまの勝利だよ〜♪」",
        lose="「うぅ〜、悔しいから次はもっと高回転までまわしちゃうぞっ！」",
    ),
    "char_ep06": dict(
        call="未来ちゃん", react_c1="「ぴこんっ！{rv}ちゃん発見！C1のコーナリング実験スタートだよー！」",
        react_w="「わーい！{code}が相手なら、300キロ時空データがいっぱい取れるねっ！」",
        win="「きゃっほーっ！はかせの大実験、だいせいこうだよーっ！」",
        lose="「むむっ、まだ計算が1.21ギガワットたりなかったみたい〜！」",
    ),
    "char_ep07": dict(
        call="零奈さん", react_c1="「……ん。{rv}、か。C1でも、わたしの後ろ姿は速いよ」",
        react_w="「……{code}、いい音。でも300キロの世界は、わたしのもの」",
        win="「……っ、勝った。帰りにいちごクレープ、かって帰ろ」",
        lose="「……くやしい。次はアクセル、ぜったい戻さない」",
    ),
    "char_ep08": dict(
        call="レオナちゃん", react_c1="「{rv}さん、せいせいどうどうC1で勝負しようっ！よろしく！」",
        react_w="「{code}が相手なら、GTRの名にかけて全力で挑ませてもらうよっ！」",
        win="「や、やった……！これがわたしの誇りの走りだよっ！」",
        lose="「うぅ、見事だったよ……！次はもっと研ぎ澄ましてくるからね！」",
    ),
    "char_ep09": dict(
        call="竜姫ちゃん", react_c1="「やっほー{rv}ちゃん♪ ちっちゃいけど手かげんしないもんねー！」",
        react_w="「えへへっ、{code}だって800馬力のまえではびゅーんって置いちゃうよ〜！」",
        win="「わーいっ！いちばんはやいのはわたしなんだからーっ！」",
        lose="「あーっ、ズルいよー！もう一回、今すぐリベンジだもんっ！」",
    ),
    "char_ep10": dict(
        call="紅羽ちゃん", react_c1="「ふふっ、{rv}さん？深紅のワルツにお付き合いくださる？」",
        react_w="「{code}なんて、私のまっかなドレスのかすかにさえ触れられないわよ♪」",
        win="「おほほっ！優雅な勝利ね、今夜の主役はやっぱり私よ♪」",
        lose="「……むぅ！リボンがちょっと乱れちゃったじゃない、次は負けないわっ！」",
    ),
    "char_ep11": dict(
        call="エリカちゃん", react_c1="「くっくっく……{rv}よ、わがやみのつばさと踊る覚悟はあるか……あっ、よろしくね！」",
        react_w="「こよいの湾岸……{code}の封印、わたしが解いてみせるぞ……えへっ♪」",
        win="「やったぁーっ！やみのちからが、ついに勝利をつかんだよっ！」",
        lose="「うぅ……まだ封印の力がたりなかったみたい……また挑むよ！」",
    ),
    "char_ep12": dict(
        call="魅音ちゃん", react_c1="「えへっ♪ 今日は王女さま自ら、{rv}ちゃんと遊んであげるねっ！」",
        react_w="「わぁっ、{code}とのナイトパレード！キラキラの湾岸にしよーっ！」",
        win="「えっへん♪ やっぱり王冠はわたしにピッタリでしょっ？」",
        lose="「あはっ、すごいね〜！次はわたし、もっと本気だしちゃうよっ！」",
    ),
}

# Rival greetings tailored to who is challenging them
RIVAL_OPENER: Dict[str, str] = {
    "char_ep01": "拓海奈「ふぁ……{call}だぁ。ちょっとねむいけど、走ろっか〜」",
    "char_ep02": "涼香「あ、{call}……！FCの計算ノート、ちゃんと試させてねっ！」",
    "char_ep03": "啓奈「ちょっと{call}！あたしのきいろいFDに挑むなんて、いい度胸ねっ！」",
    "char_ep04": "蒼依「おーっ、{call}だーっ！ボクサー四駆でぴょーんと勝負しよーっ！」",
    "char_ep05": "クラウディア「ちゃおーっ、{call}！まっかな155のV6サウンド、聴いてってー！」",
    "char_ep06": "未来「ぴこんっ！{call}はっけん！300キロじっけんに付き合ってーっ！」",
    "char_ep07": "零奈「……{call}。わたしのBN-34、追い抜けるかな」",
    "char_ep08": "レオナ「うわさの{call}だね！銀×青GTRで正々堂々、受けて立つよっ！」",
    "char_ep09": "竜姫「やっほー{call}♪ 800馬力のRZでびゅーんって遊んじゃお〜！」",
    "char_ep10": "紅羽「ふふん♪ {call}、320キロのよるにおどりましょ？」",
    "char_ep11": "エリカ「くっくっく……{call}か……あっ、えっと、よろしくおねがいしますっ！」",
    "char_ep12": "魅音「よくここまでこれたね、{call}！さいごのナイトパレード、いっくよーっ！」",
    "char_protagonist": "凛「あっ、{call}だーっ！わたしのBN-34で全力勝負しよっ！」",
}

RIVAL_CLOSER: Dict[str, str] = {
    "char_ep01": "拓海奈「……えへへ、はちろくのせなか、ちゃんとついてきてね」",
    "char_ep02": "涼香「え、えっと……わたしの理論、まけないよっ！」",
    "char_ep03": "啓奈「っ、わ、わきみなんかするなよ！いざスタートなんだからっ！」",
    "char_ep04": "蒼依「よーし、全開アタックでいくよーっ、おー！」",
    "char_ep05": "クラウディア「えっへん！11,500回転でぶっ飛ばしちゃうよー！」",
    "char_ep06": "未来「88マイルじゃぜんぜん足りないもんっ！発進だよーっ！」",
    "char_ep07": "零奈「……っ。300キロで、こたえをみせて」",
    "char_ep08": "レオナ「よしっ、せいせいどうどう、全力バトルだ！」",
    "char_ep09": "竜姫「えへへっ、油断しちゃだめだよ〜！びゅーんっていっちゃうもん！」",
    "char_ep10": "紅羽「かわいいだけじゃないんだから、みとれてていいのよ？」",
    "char_ep11": "エリカ「じゃあ……『やみのつばさ』、はっしーんっ！」",
    "char_ep12": "魅音「さぁっ！よぞらのてっぺんで、いちばんたのしいパレードを！」",
    "char_protagonist": "凛「よーい、スタート！きらきらの勝負にしよーっ！」",
}

RIVAL_WIN_DEFEAT: Dict[str, str] = {
    "char_ep01": "拓海奈「……ふあぁ、すごいね。{call}に負けちゃったぁ」",
    "char_ep02": "涼香「うぅ……{call}、はやいよぉ。ノートかきなおさなきゃ……」",
    "char_ep03": "啓奈「くそっ！{call}に負けたぁ……でも、ちょっと楽しかったかもっ！」",
    "char_ep04": "蒼依「わーお、まいったー！{call}、すっごくワクワクしたよー！」",
    "char_ep05": "クラウディア「ぱちぱちーっ！{call}、すっごくはやかったよ〜！」",
    "char_ep06": "未来「きゃっほーっ！{call}のおかげで超すごいデータ取れたよっ！」",
    "char_ep07": "零奈「……わたしが、{call}にまえをゆずるなんて」",
    "char_ep08": "レオナ「うぅ、まけたぁ！でも{call}はさいこうのライバルだよ！」",
    "char_ep09": "竜姫「あーっ、まけたーっ！{call}つよすぎだよぉ、もぅ！」",
    "char_ep10": "紅羽「……むぅ、{call}の笑顔も走りも、とっても素敵ね！」",
    "char_ep11": "エリカ「うぅ……ふういんがやぶられた……すごかったよ、{call}！」",
    "char_ep12": "魅音「えへへ、やったね{call}！きみこそが、湾岸のあたらしい王女さまっ！」",
    "char_protagonist": "凛「うわぁぁ、負けちゃったー！でも{call}と走れて最高だったよっ！」",
}

RIVAL_LOSE_TAUNT: Dict[str, str] = {
    "char_ep01": "拓海奈「ん……まだわたしのぱんださんのほうが、ちょっとはやかったみたい」",
    "char_ep02": "涼香「{call}、コーナーのでぐちを見て踏むと、もっと速くなれるよっ」",
    "char_ep03": "啓奈「ふふん♪ わたしのFDのかわいさと速さ、{call}も思い知った？」",
    "char_ep04": "蒼依「えっへん！ボクサー四駆のだっしゅ、すっごいでしょー！」",
    "char_ep05": "クラウディア「ふふーん♪ イタリアのまっかなマシン、つよかったでしょ？」",
    "char_ep06": "未来「てへぺろっ♪ はかせのDM-12、ぴかぴかで速いでしょ〜？」",
    "char_ep07": "零奈「……まだ、BN-34のかべは高いよ、{call}」",
    "char_ep08": "レオナ「ふふんっ、ぎんいろのGTRは強いんだよ！また走ろっか？」",
    "char_ep09": "竜姫「えっへん！ちっちゃくても800馬力はすっごいでしょ〜？」",
    "char_ep10": "紅羽「ふふっ、まだまだわたしの方がはやいみたいね♪」",
    "char_ep11": "エリカ「えっへん！やみのちからは、伊達じゃないんだからっ！」",
    "char_ep12": "魅音「えっへん♪ 王冠はまだまだわたしのだよっ！またいつでもきてね！」",
    "char_protagonist": "凛「えっへん！今夜のスターはわたしのBN-34だよ〜！」",
}

RIVAL_MID: Dict[str, str] = {
    "char_ep01": "拓海奈「あ、{call}とおんなじ風……なんかたのしいね〜」",
    "char_ep02": "涼香「計算どおり、{call}！ここからの立ち上がり、勝負だよっ！」",
    "char_ep03": "啓奈「ふんっ、{call}！きいろいFDから離れられると思うなよっ！」",
    "char_ep04": "蒼依「まだまだっ！{call}、ここからターボ全開だよーっ！」",
    "char_ep05": "クラウディア「きゃーっ、{call}速い〜！V6ももっと叫んでー！」",
    "char_ep06": "未来「おおっ！{call}との並走、データがいっぱい光ってるーっ！」",
    "char_ep07": "零奈「……悪くない、{call}。もっとアクセル、踏み込んで」",
    "char_ep08": "レオナ「いい走りだね、{call}！最後まで全力でいこうっ！」",
    "char_ep09": "竜姫「えへへっ、{call}！ここからはRZの本気みせちゃうよ〜！」",
    "char_ep10": "紅羽「いいわよ{call}、深紅のテールについてらっしゃい♪」",
    "char_ep11": "エリカ「ほ、ほら{call}！やみの加速はここからだぞーっ！」",
    "char_ep12": "魅音「すごーい{call}！もっとキラキラに、320キロの先へ行こっ！」",
    "char_protagonist": "凛「わーい{call}！すっごくいい勝負だよっ、まだまだ踏むよー！」",
}

# 13 Bespoke Same-Character Mirror Match Scripts (同キャラ対戦!)
MIRROR_SCRIPTS: Dict[str, Dict[str, Any]] = {
    "char_protagonist": dict(
        name="天宮 凛 (影)", title="星鏡のシャドウヒロイン", color="#1C2234",
        intro=[
            "凛(影)「えへっ、鏡の中からこんにちは〜！もうひとりのわたしだよっ」",
            "凛「えーっ！？わたしとおんなじ星ピンにジャケットの子がいるーっ！」",
            "凛(影)「どっちがホンモノの夜明けヒロインか、湾岸できめよーっ！」",
        ],
        win=[
            "凛(影)「うわぁぁ、負けちゃったぁ！さすがホンモノのわたしだねっ」",
            "凛「やったーっ！でももうひとりのわたしも、すっごく速かったよ〜！」",
        ],
        lose=[
            "凛(影)「えっへん！今日からはわたしが主役の凛ちゃんだよ〜♪」",
            "凛「あーっ、とられちゃったー！もう一回でとりかえすよーっ！」",
        ],
        mid="凛(影)「ふふん♪ わたしのクセ、ぜんぶお見通しなんだからね〜！」",
    ),
    "char_ep01": dict(
        name="藤咲 拓海奈 (影)", title="ねぼけ鏡のパンダちゃん", color="#22252E",
        intro=[
            "拓海奈(影)「ふぁ……なんか鏡みてたら、もうひとりふえちゃった〜」",
            "拓海奈「ん……？おんなじパンダパーカー……どっちがねむいんだろ〜」",
            "拓海奈(影)「……じゃあ、先にゴールしたほうが早く寝ていいよ〜」",
        ],
        win=[
            "拓海奈(影)「……ふあぁ、まけちゃった。わたしよりぱんだ愛がふかいね」",
            "拓海奈「えへへ、勝ったからゆっくりお布団はいれるね〜」",
        ],
        lose=[
            "拓海奈(影)「ん……わたしのほうが、ちょっとだけ目がさめてたみたい」",
            "拓海奈「ふあぁ……じゃあ次はわたしがカフェオレのんでくるね〜」",
        ],
        mid="拓海奈(影)「……あ、そのライン、わたしもよくとおるところだ〜」",
    ),
    "char_ep02": dict(
        name="高嶺 涼香 (影)", title="もう一つの白い計算式", color="#1E2842",
        intro=[
            "涼香(影)「こんにちは、わたし。同じFC、同じ理論……計算勝負だよ」",
            "涼香「えっ、えぇっ！？ノートまで一緒なんて、びっくりしちゃうよぉ！」",
            "涼香(影)「迷わないほうが速いの……さぁ、スタートだよっ！」",
        ],
        win=[
            "涼香(影)「うぅ……わたし以上の理論値が出ちゃうなんて……」",
            "涼香「えへへ……わたしも少しずつ成長してたんだね！」",
        ],
        lose=[
            "涼香(影)「ふふ、計算の精度はまだわたしのほうが上みたいだよっ」",
            "涼香「うぅ、自分自身に負けちゃうなんて……ノート見直さなきゃ！」",
        ],
        mid="涼香(影)「そのブレーキ位置、完璧だけど……わたしも知ってるよっ！」",
    ),
    "char_ep03": dict(
        name="高嶺 啓奈 (影)", title="鏡夜のゴールドドリル", color="#1D1F26",
        intro=[
            "啓奈(影)「ちょっとアンタ！なんであたしと同じツインドリルなのよっ！」",
            "啓奈「そ、それこっちのセリフだしっ！きいろいFDのマネしないでよねっ！」",
            "啓奈(影)「いいわ、どっちが本物のあたしかC1外回りで証明してやるっ！」",
        ],
        win=[
            "啓奈(影)「きぃぃっ！本物のあたしに負けるなんて悔しすぎっ！」",
            "啓奈「おーっほっほ！やっぱりあたしは世界にひとりだけよっ！」",
        ],
        lose=[
            "啓奈(影)「ふふん♪ ツインドリルのツヤも速さも、あたしの勝ちねっ！」",
            "啓奈「うぅぅ、自分に負けただなんて……ぜったいおねえちゃんに内緒よっ！」",
        ],
        mid="啓奈(影)「アンタの負けず嫌い、あたしにはまるっとお見通しよっ！」",
    ),
    "char_ep04": dict(
        name="六連星 蒼依 (影)", title="もう一匹の蒼いボクサー", color="#E6ECF5",
        intro=[
            "蒼依(影)「ヤッホーあたしーっ！おんなじGC-8、すっごいじゃん！」",
            "蒼依「うわぁぁ、ツインボクサーだぁ！なんだかワクワクが2倍だねっ！」",
            "蒼依(影)「どっちのターボが元気に吼えるか、びゅーんと競争しよーっ！」",
        ],
        win=[
            "蒼依(影)「わーお、負けたー！本物のあたし、めちゃくちゃ速いねっ！」",
            "蒼依「えっへん！すっごく楽しかったから、またいっしょに走ろーっ！」",
        ],
        lose=[
            "蒼依(影)「やっほー勝利だーっ！やっぱりボクサーサウンド最強だね！」",
            "蒼依「あははっ、もうひとりのあたしもやるじゃん！次は勝つよーっ！」",
        ],
        mid="蒼依(影)「ダブルボクサーサウンド！C1がビリビリしてるねーっ！」",
    ),
    "char_ep05": dict(
        name="クラウディア (影)", title="鏡の国の赤いおひめさま", color="#E8ECF2",
        intro=[
            "クラウディア(影)「ちゃおーっ！もうひとりのミラノのおひめさまだよ〜！」",
            "クラウディア「わぁっ！おんなじベレー帽の子がもうひとり！かわいーっ！」",
            "クラウディア(影)「えっへん！11,500回転のデュエット、はじめちゃおっか♪」",
        ],
        win=[
            "クラウディア(影)「ぱちぱちーっ！本物のわたし、とってもエレガンテ〜！」",
            "クラウディア「やったーっ！ごほうびにケーキ2つ食べちゃおっか♪」",
        ],
        lose=[
            "クラウディア(影)「ふふーん♪ 今夜の赤いおひめさまはわたしだよ〜！」",
            "クラウディア「むぅ〜、わたしに負けちゃうなんて！もう一回勝負だもんっ！」",
        ],
        mid="クラウディア(影)「るんるん♪ ふたりでV6ひびかせるの、たのしーねっ！」",
    ),
    "char_ep06": dict(
        name="時任 未来 (影)", title="タイムパラドクス博士", color="#1A222E",
        intro=[
            "未来(影)「ぴこんっ！大変だーっ！未来のじぶんが来ちゃったよーっ！」",
            "未来「えぇーっ！？300キロ実験でタイムパラドクス起きちゃったぁ！？」",
            "未来(影)「どっちがホンモノのはかせか、湾岸300キロで検証だよーっ！」",
        ],
        win=[
            "未来(影)「きゃっほーっ！さすが本物のはかせ、観測データ完璧だよっ！」",
            "未来「わーい！これでじくうもバッチリ元どおりだね〜！」",
        ],
        lose=[
            "未来(影)「てへぺろっ♪ 未来のわたしのほうがちょっと進化してたみたい！」",
            "未来「むむっ！過去の自分にも負けないように、もっと改造するもんっ！」",
        ],
        mid="未来(影)「ぴぴぴっ！同じ思考回路だから、追い抜きタイミングも一緒だよ！」",
    ),
    "char_ep07": dict(
        name="黒羽 零奈 (影)", title="鏡面の漆黒BN-34", color="#141820",
        intro=[
            "零奈(影)「……ん。鏡のむこうから、もうひとりのわたし」",
            "零奈「……光るねこみみヘッドホン。少しだけ、ふしぎなきぶん」",
            "零奈(影)「……言葉はいらない。どちらが速いか、300キロで決めよ」",
        ],
        win=[
            "零奈(影)「……完敗。やっぱり、わたしの本気は本物だね」",
            "零奈「……うん。帰りにクレープ、ふたつ買ってもいいかも」",
        ],
        lose=[
            "零奈(影)「……まだ、鏡のほうが少しだけ速かったみたい」",
            "零奈「……むぅ。自分に負けるの、ちょっとだけ悔しい」",
        ],
        mid="零奈(影)「……わたしのクセ、ぜんぶ読んでるんだ。おもしろいね」",
    ),
    "char_ep08": dict(
        name="レオナ (影)", title="白銀反転の小騎士", color="#1B2A48",
        intro=[
            "レオナ(影)「まさか、自分自身と銀×青GTRで向き合う日が来るなんてね」",
            "レオナ「鏡写しみたいだけど……負けられないよ！全力でいかせてもらうっ！」",
            "レオナ(影)「ああ、いい目だ！湾岸線で正々堂々、最高の勝負をしようっ！」",
        ],
        win=[
            "レオナ(影)「見事だ……本物のわたしの走り、しかと見届けたよ！」",
            "レオナ「ふぅ……自分と戦うって、すっごく熱いんだね！」",
        ],
        lose=[
            "レオナ(影)「わたしもまだまだ鍛えられるってことだな。再戦を待ってるよ」",
            "レオナ「うぅ……くやしいっ！次は絶対に超えてみせるからねっ！」",
        ],
        mid="レオナ(影)「同じマシンの限界勝負……最高に胸がどきどきするよっ！」",
    ),
    "char_ep09": dict(
        name="神崎 竜姫 (影)", title="双子ツインテの影魔王", color="#1E1822",
        intro=[
            "竜姫(影)「やっほーわたし♪ ぴんくツインテが2人って可愛さ最強じゃなーい？」",
            "竜姫「あっ、ホントだぁ！800馬力のRZが2台並んだらすっごいね〜！」",
            "竜姫(影)「でも主役はひとりだけだよ〜！びゅーんって決めちゃおっ！」",
        ],
        win=[
            "竜姫(影)「あーっ、負けちゃったぁ！本物のわたし、やっぱり最強だね♪」",
            "竜姫「えへへーっ♪ でも鏡のわたしも可愛くて速かったよ〜！」",
        ],
        lose=[
            "竜姫(影)「えっへん！今日からはわたしが本物の竜姫ちゃんなんだもん！」",
            "竜姫「むぅーっ！ぜったい譲らないもん！もう一回勝負だよっ！」",
        ],
        mid="竜姫(影)「えへへっ、ふたごの800馬力バトル、どきどきするね〜♪」",
    ),
    "char_ep10": dict(
        name="鳳 紅羽 (影)", title="漆黒レースの深紅影", color="#1A1116",
        intro=[
            "紅羽(影)「あら、ごきげんよう。鏡の国のもうひとりの紅羽ですわ」",
            "紅羽「まあ！深紅のドレスもSF-40もそっくり……ふふん、おもしろいわね♪」",
            "紅羽(影)「どちらのツインターボがより優雅か、湾岸で踊りましょう？」",
        ],
        win=[
            "紅羽(影)「……お見事ね。やっぱり本物の私の方がきらめいてるわ！」",
            "紅羽「おほほっ♪ 自分自身と競い合うのも悪くない夜ですこと！」",
        ],
        lose=[
            "紅羽(影)「ふふっ、まだまだ美しさも速さも私の方が一枚上手みたいね♪」",
            "紅羽「……むぅ！リボンを直したらすぐ再戦よ、覚悟なさいっ！」",
        ],
        mid="紅羽(影)「ふふん♪ 320キロのワルツ、息がぴったりですこと！」",
    ),
    "char_ep11": dict(
        name="エリカ (影)", title="真なる闇の蝶々影", color="#1A1424",
        intro=[
            "エリカ(影)「くっくっく……ついに現れたか、わが鏡の分身よ……あっ、こんにちわっ！」",
            "エリカ「ふぉぉ、蝶々りぼんまで同じだぁ……これが『やみの鏡像』……！」",
            "エリカ(影)「さぁ、どちらが真の『やみのつばさ』か、決着をつけるぞーっ！」",
        ],
        win=[
            "エリカ(影)「うぅ……本物の封印にはかなわなかったか……すごかったよ！」",
            "エリカ「えっへん！真のやみの王は、やっぱりわたしだったのだー！」",
        ],
        lose=[
            "エリカ(影)「ふふんっ、やみの力はまだまだわたしの方が上なのだっ！」",
            "エリカ「うぅぅ、鏡のわたし強すぎるよぉ……修行してくるもんっ！」",
        ],
        mid="エリカ(影)「くっくっく……わたしの動きがバレている……だとっ！」",
    ),
    "char_ep12": dict(
        name="朝倉 魅音 (影)", title="双王冠のシャドウ女帝", color="#181222",
        intro=[
            "魅音(影)「ふふっ♪ 鏡のむこうにも王冠が光ってる……不思議だねっ」",
            "魅音「わぁ、もうひとりのわたしだぁ！SF-80が2台って、すっごい迫力だねっ！」",
            "魅音(影)「どっちが夜空のてっぺんに似合うか、いちばん楽しいパレードをしよっ！」",
        ],
        win=[
            "魅音(影)「……えへへ、完敗だねっ！王冠はやっぱり本物のきみのもの！」",
            "魅音「わーいっ！自分と全力で走れたの、すっごくキラキラだったよ〜！」",
        ],
        lose=[
            "魅音(影)「えっへん♪ 今夜だけは影の王女さまが1位だよっ！」",
            "魅音「あはっ、負けちゃった！次はぜったい取り返すからね〜！」",
        ],
        mid="魅音(影)「すごいスピードっ！ふたりのSF-80が夜空を追い越してくよ〜！」",
    ),
}


def _car_code(car_id: str) -> str:
    for row in CAR_SPECS:
        if row[0] == car_id:
            return row[3]
    return car_id


def _build_partner_scripts(ep: Dict[str, Any], char_map: Dict[str, Dict[str, Any]]) -> List[Dict[str, Any]]:
    rival_id = ep["rivalCharId"]
    rival_ch = char_map[rival_id]
    rival_short = rival_ch["shortName"]
    course_is_wangan = ep["courseId"] == "WanganBayshore"
    code = _car_code(ep["rivalCarId"])
    scripts: List[Dict[str, Any]] = []

    for p in CHARACTERS:
        pid = p["id"]
        pshort = p["shortName"]
        pv = PARTNER_VOICES[pid]

        # 1. Same-Character Mirror Match (同キャラ対戦!)
        if pid == rival_id:
            ms = MIRROR_SCRIPTS[pid]
            scripts.append({
                "partnerCharId": pid,
                "isMirror": True,
                "mirrorRivalName": ms["name"],
                "mirrorRivalTitle": ms["title"],
                "mirrorRivalColor": ms["color"],
                "introLines": ms["intro"],
                "winLines": ms["win"],
                "loseLines": ms["lose"],
                "rivalMidCutIn": ms["mid"],
            })
            continue

        # 2. Canonical protagonist (天宮 凛) on Ep.01..Ep.12 keeps exact original lines!
        if pid == "char_protagonist" and ep["episode"] <= 12:
            scripts.append({
                "partnerCharId": pid,
                "isMirror": False,
                "mirrorRivalName": "",
                "mirrorRivalTitle": "",
                "mirrorRivalColor": "",
                "introLines": list(ep["introLines"]),
                "winLines": list(ep["winLines"]),
                "loseLines": list(ep["loseLines"]),
                "rivalMidCutIn": RIVAL_MID[rival_id].format(call="りんちゃん"),
            })
            continue

        # 3. Special canonical sister battles (高嶺 涼香 ⇔ 高嶺 啓奈)
        if pid == "char_ep02" and rival_id == "char_ep03":
            scripts.append({
                "partnerCharId": pid,
                "isMirror": False,
                "mirrorRivalName": "",
                "mirrorRivalTitle": "",
                "mirrorRivalColor": "",
                "introLines": [
                    "啓奈「おねえちゃんっ！いつまで『計算ノート』なんか信じてるのよ！」",
                    "涼香「け、啓奈ちゃん……姉妹ゲンカじゃなくて、FCとFDの勝負だよっ！」",
                    "啓奈「ふんっ、妹の方が速いってC1外回りで証明してあげるわっ！」",
                ],
                "winLines": [
                    "啓奈「うぅ……おねえちゃんに負けたぁ……やっぱり計算すごいかも」",
                    "涼香「えへへ、啓奈ちゃんもすっごく速かったよ。帰りにアイス食べよ？」",
                ],
                "loseLines": [
                    "啓奈「えっへん♪ やったぁ、おねえちゃんに勝っちゃったー！」",
                    "涼香「うぅ……いもうと、ほんとに強くなったね……」",
                ],
                "rivalMidCutIn": "啓奈「おねえちゃん！わたしのきいろいFD、もっと見直してよねっ！」",
            })
            continue

        if pid == "char_ep03" and rival_id == "char_ep02":
            scripts.append({
                "partnerCharId": pid,
                "isMirror": False,
                "mirrorRivalName": "",
                "mirrorRivalTitle": "",
                "mirrorRivalColor": "",
                "introLines": [
                    "涼香「啓奈ちゃん……本気でわたしとC1を走るの？」",
                    "啓奈「あたりまえでしょっ！おねえちゃんのFC、今夜こそ追い越すんだからっ！」",
                    "涼香「えへっ……じゃあ、おねえちゃんも手かげんしないよっ！」",
                ],
                "winLines": [
                    "涼香「うぅ……啓奈ちゃんのFD、もう止まらないくらい速いね……」",
                    "啓奈「おーっほっほ！……って、う、うれしいんだからなっ、おねえちゃん！」",
                ],
                "loseLines": [
                    "涼香「ふふっ、おねえちゃんの白いFCもまだまだ負けないよっ！」",
                    "啓奈「きぃぃっ！さすがにおねえちゃんね、次は絶対勝つもんっ！」",
                ],
                "rivalMidCutIn": "涼香「啓奈ちゃん、ラインがキレイになったね……おねえちゃん嬉しいよ！」",
            })
            continue

        # 4. Dynamic Partner-Specific Script (zero hardcoded "凛" / "りん"!)
        p_call = pv["call"]
        react_tmpl = pv["react_w"] if course_is_wangan else pv["react_c1"]
        partner_react = f"{pshort}{react_tmpl.format(rv=rival_short, code=code)}"
        partner_win = f"{pshort}{pv['win']}"
        partner_lose = f"{pshort}{pv['lose']}"

        if ep["episode"] == 12:
            intro = [
                f"魅音「よくここまでこれたね、{p_call}！みんなのきらきらをあつめて！」",
                partner_react,
                f"魅音「さぁっ！よぞらのてっぺんで、{p_call}といちばん楽しいパレードを！」",
            ]
            win = [
                RIVAL_WIN_DEFEAT[rival_id].format(call=p_call),
                partner_win,
                "魅音「これからもずっと、なかよく首都高で走ろうねっ！」",
            ]
            lose = [RIVAL_LOSE_TAUNT[rival_id].format(call=p_call), partner_lose]
        elif pid == "char_ep12":
            # Rival reacts with excitement when Wangan Princess 魅音 comes to challenge!
            intro = [
                f"{rival_short}「えぇっ！？湾岸の王女さま、{p_call}が来てくれたのっ！？」",
                partner_react,
                RIVAL_CLOSER[rival_id].format(call=p_call),
            ]
            win = [RIVAL_WIN_DEFEAT[rival_id].format(call=p_call), partner_win]
            lose = [RIVAL_LOSE_TAUNT[rival_id].format(call=p_call), partner_lose]
        else:
            intro = [
                RIVAL_OPENER[rival_id].format(call=p_call),
                partner_react,
                RIVAL_CLOSER[rival_id].format(call=p_call),
            ]
            win = [RIVAL_WIN_DEFEAT[rival_id].format(call=p_call), partner_win]
            lose = [RIVAL_LOSE_TAUNT[rival_id].format(call=p_call), partner_lose]

        scripts.append({
            "partnerCharId": pid,
            "isMirror": False,
            "mirrorRivalName": "",
            "mirrorRivalTitle": "",
            "mirrorRivalColor": "",
            "introLines": intro,
            "winLines": win,
            "loseLines": lose,
            "rivalMidCutIn": RIVAL_MID[rival_id].format(call=p_call),
        })

    return scripts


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

    char_map = {c["id"]: c for c in CHARACTERS}
    episodes_out = []
    total_scripts = 0
    for ep in STORY_EPISODES:
        ep_copy = dict(ep)
        p_scripts = _build_partner_scripts(ep, char_map)
        ep_copy["partnerScripts"] = p_scripts
        total_scripts += len(p_scripts)
        episodes_out.append(ep_copy)

    with open(os.path.join(DATA_DIR, "cars_database.json"), "w", encoding="utf-8") as f:
        json.dump({"cars": cars}, f, ensure_ascii=False, indent=2)

    with open(os.path.join(DATA_DIR, "characters_database.json"), "w", encoding="utf-8") as f:
        json.dump({"characters": CHARACTERS}, f, ensure_ascii=False, indent=2)

    with open(os.path.join(DATA_DIR, "story_episodes.json"), "w", encoding="utf-8") as f:
        json.dump({"episodes": episodes_out}, f, ensure_ascii=False, indent=2)

    print(f"[WGMT-DATA] cars={len(cars)} chars={len(CHARACTERS)} episodes={len(episodes_out)} partnerScripts={total_scripts}")


if __name__ == "__main__":
    main()
