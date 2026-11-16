#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LocalizationAutoBuilder
{
    private const string OutputFolder = "Assets/Resources/Localization";
    private const string EnglishJsonPath = OutputFolder + "/en.json";

    private class Row
    {
        public string k, en, tr, es, ru, ja, zh;
        public Row(string k, string en, string tr, string es, string ru, string ja, string zh)
        {
            this.k = k; this.en = en; this.tr = tr; this.es = es; this.ru = ru; this.ja = ja; this.zh = zh;
        }
    }

    private static readonly Row[] Database = new Row[]
    {
        // --- ANA MENÜ & GENEL UI ---
        new("ui_text_tmp_10", "PLAY", "OYNA", "JUGAR", "ИГРАТЬ", "プレイ", "开始游戏"),
        new("ui_text_tmp_11", "Settings", "Ayarlar", "Ajustes", "Настройки", "設定", "设置"),
        new("ui_text_tmp_12", "Exit", "Çıkış", "Salir", "Выход", "終了", "退出"),
        new("ui_text_tmp", "BUY", "SATIN AL", "COMPRAR", "КУПИТЬ", "購入", "购买"),
        new("ui_text_tmp_3", "$50", "$50", "$50", "$50", "$50", "$50"),
        new("ui_text_tmp_4", "New Laundry", "Yeni Çamaşır", "Nueva Prenda", "Новая вещь", "新アイテム", "新衣物"),
        new("ui_text_tmp_5", "Random", "Rastgele", "Aleatorio", "Случайно", "ランダム", "随机"),
        new("ui_rewardtext", "+999", "+999", "+999", "+999", "+999", "+999"),
        new("world3d_text_tmp_1", "0/20", "0/20", "0/20", "0/20", "0/20", "0/20"),

        // --- KARAKTERLER & ODALAR ---
        new("so_charactertypedata_aircraft_charactername", "Cargo Plane", "Kargo Uçağı", "Avión de Carga", "Грузовой самолёт", "貨物機", "货运飞机"),
        new("so_charactertypedata_baby_charactername", "Baby", "Bebek", "Bebé", "Малыш", "赤ちゃん", "宝宝"),
        new("so_transfermachineprofile_dryingroom_profilename", "Dryer Chute", "Kurutma Hattı", "Conducto de Secado", "Линия сушки", "乾燥シュート", "烘干通道"),
        new("so_charactertypedata_girl_charactername", "Worker Bot", "Yardımcı Bot", "Bot Ayudante", "Бот-помощник", "お助けボット", "助手机器人"),
        new("so_transfermachineprofile_ironroom_profilename", "Ironing Room", "Ütü Odası", "Sala de Planchado", "Гладильная", "アイロン室", "熨烫间"),
        new("so_charactertypedata_laundrythrowermachinedata_charactername", "Laundry Generator", "Çamaşır Üreteci", "Generador de Ropa", "Генератор белья", "洗濯物メーカー", "衣物制造机"),
        new("so_charactertypedata_oldman_charactername", "Old Man", "Yaşlı Amca", "Anciano", "Старик", "おじいさん", "老爷爷"),
        new("so_transfermachineprofile_washingroom_profilename", "Washer Chute", "Yıkama Hattı", "Conducto de Lavado", "Линия стирки", "洗濯シュート", "洗衣通道"),

        // --- ÇAMAŞIR İSİMLERİ ---
        new("so_laundrydata_babydiaper_laundryname", "Diaper", "Bebek Bezi", "Pañal", "Подгузник", "おむつ", "纸尿裤"),
        new("so_laundrydata_bikinibottom_laundryname", "Bikini Bottom", "Bikini Altı", "Braguita de Bikini", "Плавки", "ビキニボトム", "比基尼下装"),
        new("so_laundrydata_bikinitop_laundryname", "Bikini Top", "Bikini Üstü", "Top de Bikini", "Лиф бикини", "ビキニトップ", "比基尼上装"),
        new("so_laundrydata_hatdata_laundryname", "Hat", "Şapka", "Sombrero", "Шляпа", "帽子", "帽子"),
        new("so_laundrydata_pant_laundryname", "Pants", "Pantolon", "Pantalón", "Брюки", "ズボン", "长裤"),
        new("so_laundrydata_parachute_laundryname", "Parachute", "Paraşüt", "Paracaídas", "Парашют", "パラシュート", "降落伞"),
        new("so_laundrydata_pillowdata_laundryname", "Pillow", "Yastık", "Almohada", "Подушка", "枕", "枕头"),
        new("so_laundrydata_pinkbriefs_laundryname", "Underwear", "İç Çamaşırı", "Ropa Interior", "Нижнее бельё", "下着", "内裤"),
        new("so_laundrydata_shortdata_laundryname", "Shorts", "Şort", "Pantalón Corto", "Шорты", "ショートパンツ", "短裤"),
        new("so_laundrydata_skirtgirl_laundryname", "Skirt", "Etek", "Falda", "Юбка", "スカート", "短裙"),
        new("so_laundrydata_socksprefab_laundryname", "Socks", "Çorap", "Calcetines", "Носки", "靴下", "袜子"),
        new("so_laundrydata_tigerskine_laundryname", "Tiger Pelt", "Kaplan Postu", "Piel de Tigre", "Шкура тигра", "トラの毛皮", "虎皮"),
        new("so_laundrydata_tshirt_laundryname", "T-Shirt", "Tişört", "Camiseta", "Футболка", "Tシャツ", "T恤"),

        // --- GÖREVLER (QUESTS) ---
        new("so_questdata_dyn_01_wash50_questtitle", "Collect 50 Dirty Clothes", "50 Kirli Çamaşır Topla", "Recoge 50 Prendas Sucias", "Соберите 50 грязных вещей", "汚れ物を50個集めよう", "收集50件脏衣服"),
        new("so_questdata_dyn_02_cash2500_questtitle", "Earn $2,500", "$2,500 Kazan", "Gana $2,500", "Заработайте $2,500", "$2,500稼ごう", "赚取 $2,500"),
        new("so_questdata_dyn_03_hire2workers_questtitle", "Hire 2 Workers", "2 Çalışan Al", "Contrata 2 Empleados", "Наймите 2 работников", "スタッフを2人雇おう", "雇佣2名员工"),
        new("so_questdata_dyn_04_buymachine_questtitle", "Buy 1 Machine", "1 Makine Al", "Compra 1 Máquina", "Купите 1 машину", "洗濯機を1台買おう", "购买1台机器"),
        new("so_questdata_dyn_05_unlockroom_questtitle", "Unlock a New Room", "Yeni Oda Aç", "Desbloquea una Sala", "Откройте новую комнату", "新しい部屋を解放しよう", "解锁新房间"),
        new("so_questdata_dyn_06_dry30laundries_questtitle", "Dry 30 Clothes", "30 Çamaşır Kurut", "Seca 30 Prendas", "Высушите 30 вещей", "洗濯物を30個乾かそう", "烘干30件衣物"),
        new("so_questdata_dyn_07_deliver25clean_questtitle", "Deliver 25 Clean Clothes", "25 Temiz Çamaşır Teslim Et", "Entrega 25 Prendas Limpias", "Доставьте 25 чистых вещей", "きれいな服を25個届けよう", "交付25件干净衣物"),
        new("so_questdata_dyn_08_iron20laundries_questtitle", "Iron 20 Clothes", "20 Çamaşır Ütüle", "Plancha 20 Prendas", "Погладьте 20 вещей", "洗濯物を20個アイロンがけ", "熨烫20件衣物"),
        new("so_questdata_dyn_09_pack15boxes_questtitle", "Pack 15 Boxes", "15 Kutu Paketle", "Empaca 15 Cajas", "Упакуйте 15 коробок", "15箱梱包しよう", "打包15个箱子"),
        new("so_questdata_dyn_10_send5trucks_questtitle", "Send 5 Delivery Trucks", "5 Kargo Aracı Gönder", "Envía 5 Camiones", "Отправьте 5 грузовиков", "トラックを5台出荷しよう", "派出5辆货车"),
        new("so_questdata_end_01_iron_questtitle", "Buy an Iron", "Ütü Satın Al", "Compra una Plancha", "Купите утюг", "アイロンを買おう", "购买熨斗"),
        new("so_questdata_end_01_ironroom_questtitle", "Unlock Ironing Room", "Ütü Odasını Aç", "Desbloquea Sala de Planchado", "Откройте гладильную", "アイロン室を解放しよう", "解锁熨烫间"),
        new("so_questdata_end_02_iron1_questtitle", "Iron 1 Item", "1 Çamaşır Ütüle", "Plancha 1 Prenda", "Погладьте 1 вещь", "1個アイロンがけしよう", "熨烫1件衣物"),
        new("so_questdata_end_03_autoironskill_questtitle", "Unlock Auto-Ironing", "Otomatik Ütüyü Aç", "Desbloquea Autoplanchado", "Откройте автоглажку", "自動アイロンを解放しよう", "解锁自动熨烫"),
        new("so_questdata_end_04_iron100_questtitle", "Iron 100 Items", "100 Çamaşır Ütüle", "Plancha 100 Prendas", "Погладьте 100 вещей", "100個アイロンがけしよう", "熨烫100件衣物"),
        new("so_questdata_end_04_packmachine_questtitle", "Buy Packaging Machine", "Paketleme Makinesi Al", "Compra Empacadora", "Купите упаковщик", "梱包機を買おう", "购买打包机"),
        new("so_questdata_end_05_deliver10_questtitle", "Deliver 10 Packages", "10 Paket Teslim Et", "Entrega 10 Paquetes", "Доставьте 10 посылок", "荷物を10個届けよう", "交付10个包裹"),
        new("so_questdata_end_06_pack1_questtitle", "Pack 1 Box", "1 Kutu Paketle", "Empaca 1 Caja", "Упакуйте 1 коробку", "1箱梱包しよう", "打包1个箱子"),
        new("so_questdata_end_06_skillmax_questtitle", "Unlock 50 Skills", "50 Yetenek Aç", "Desbloquea 50 Habilidades", "Откройте 50 навыков", "スキルを50個解放しよう", "解锁50个技能"),
        new("so_questdata_end_07_deliver1_questtitle", "Ship 1 Truckload", "Kamyonla 1 Paket Gönder", "Envía 1 Paquete en Camión", "Отправьте 1 груз машиной", "トラックで1個出荷しよう", "用货车运送1个包裹"),
        new("so_questdata_end_09_deliver100_questtitle", "Deliver 100 Packages", "100 Paket Teslim Et", "Entrega 100 Paquetes", "Доставьте 100 посылок", "荷物を100個届けよう", "交付100个包裹"),
        new("so_questdata_end_10_deliver500_questtitle", "Deliver 500 Packages", "500 Paket Teslim Et", "Entrega 500 Paquetes", "Доставьте 500 посылок", "荷物を500個届けよう", "交付500个包裹"),
        new("so_questdata_end_11_deliver1000_questtitle", "Deliver 1,000 Packages", "1.000 Paket Teslim Et", "Entrega 1,000 Paquetes", "Доставьте 1,000 посылок", "荷物を1,000個届けよう", "交付1,000个包裹"),
        new("so_questdata_end_12_skillmax_questtitle", "Max Out All Skills", "Tüm Yetenekleri Fullet", "Maximiza Todas las Habilidades", "Прокачайте все навыки", "全スキルを最大強化しよう", "升满所有技能"),
        new("so_questdata_inf_01_collect_questtitle", "Collect Dirty Clothes", "Kirli Çamaşır Topla", "Recoge Ropa Sucia", "Собирайте грязное бельё", "汚れ物を集めよう", "收集脏衣服"),
        new("so_questdata_inf_01_wash_questtitle", "Wash Clothes", "Çamaşır Yıka", "Lava Ropa", "Стирайте бельё", "洗濯物を洗おう", "清洗衣物"),
        new("so_questdata_inf_02_earn_questtitle", "Earn Cash", "Para Kazan", "Gana Dinero", "Зарабатывайте деньги", "お金を稼ごう", "赚取现金"),
        new("so_questdata_inf_03_deliver_questtitle", "Deliver Packages", "Paket Teslim Et", "Entrega Paquetes", "Доставляйте посылки", "荷物を届けよう", "交付包裹"),
        new("so_questdata_intro_01_worker15_questtitle", "Hire 15 Workers", "15 Çalışan Al", "Contrata 15 Trabajadores", "Наймите 15 работников", "スタッフを15人雇おう", "雇佣15名员工"),
        new("so_questdata_intro_02_buybot_questtitle", "Buy Collector Bot", "Toplayıcı Bot Al", "Compra Bot Recolector", "Купите бота-сборщика", "回収ボットを買おう", "购买收集机器人"),
        new("so_questdata_intro_03_hiregirl_questtitle", "Hire 1 Helper Girl", "1 Yardımcı Kız Al", "Contrata 1 Ayudante", "Наймите 1 помощницу", "アシスタントを1人雇おう", "雇佣1名女助手"),
        new("so_questdata_intro_03_skill7_questtitle", "Unlock 7 Skills", "7 Yetenek Aç", "Desbloquea 7 Habilidades", "Откройте 7 навыков", "スキルを7個解放しよう", "解锁7个技能"),
        new("so_questdata_intro_04_hirebaby_questtitle", "Hire 1 Baby", "1 Bebek Al", "Contrata 1 Bebé", "Наймите 1 малыша", "赤ちゃんを1人雇おう", "雇佣1名宝宝"),
        new("so_questdata_intro_05_hiretiger_questtitle", "Hire 1 Tiger", "1 Kaplan Al", "Contrata 1 Tigre", "Наймите 1 тигра", "トラを1頭雇おう", "雇佣1只老虎"),
        new("so_questdata_intro_06_skill1_questtitle", "Upgrade 1 Skill", "1 Yetenek Geliştir", "Mejora 1 Habilidad", "Улучшите 1 навык", "スキルを1つ強化しよう", "升级1个技能"),
        new("so_questdata_intro_08_spendcash500_questtitle", "Spend $500", "$500 Harca", "Gasta $500", "Потратьте $500", "$500使おう", "花费 $500"),
        new("so_questdata_intro_09_spenddet20_questtitle", "Spend 20 Detergent", "20 Deterjan Harca", "Gasta 20 Detergente", "Потратьте 20 порошка", "洗剤を20個使おう", "消耗20份洗衣液"),
        new("so_questdata_mid_01_secondmachine_questtitle", "Unlock 2nd Washer Slot", "2. Makine Yerini Aç", "Desbloquea 2ª Lavadora", "Откройте 2-е место машины", "2台目の枠を解放しよう", "解锁第2个洗衣机槽"),
        new("so_questdata_mid_02_buymachine_questtitle", "Buy a New Washer", "Yeni Makine Al", "Compra Lavadora Nueva", "Купите новую машину", "新しい洗濯機を買おう", "购买新洗衣机"),
        new("so_questdata_mid_03_buythrower_questtitle", "Buy Laundry Launcher", "Çamaşır Fırlatıcı Al", "Compra Lanzador de Ropa", "Купите пушку белья", "洗濯物ランチャーを買おう", "购买抛衣机"),
        new("so_questdata_mid_03_dryerroom_questtitle", "Unlock Dryer Room", "Kurutma Odasını Aç", "Desbloquea Sala de Secado", "Откройте сушильную", "乾燥室を解放しよう", "解锁烘干室"),
        new("so_questdata_mid_04_transfermachine_questtitle", "Buy Transfer Chute", "Aktarma Hattı Al", "Compra Cinta de Envío", "Купите конвейер", "転送機を買おう", "购买传输机"),
        new("so_questdata_mid_04_worker40_questtitle", "Reach 40 Workers", "40 Çalışana Ulaş", "Llega a 40 Trabajadores", "Наймите 40 работников", "スタッフ40人を達成しよう", "拥有40名员工"),
        new("so_questdata_mid_05_catapult_questtitle", "Buy a Catapult", "Mancınık Al", "Compra una Catapulta", "Купите катапульту", "カタパルトを買おう", "购买弹射器"),
        new("so_questdata_mid_06_fan_questtitle", "Buy a Fan", "Vantilatör Al", "Compra un Ventilador", "Купите вентилятор", "ファンを買おう", "购买风扇"),
        new("so_questdata_mid_07_skill25_questtitle", "Unlock 25 Skills", "25 Yetenek Aç", "Desbloquea 25 Habilidades", "Откройте 25 навыков", "スキルを25個解放しよう", "解锁25个技能"),
        new("so_questdata_mid_09_startcombi_questtitle", "Turn On the Boiler", "Kombiyi Çalıştır", "Enciende la Caldera", "Включите бойлер", "ボイラーを起動しよう", "开启锅炉"),
        new("so_questdata_mid_10_buyaircraft_questtitle", "Buy Cargo Plane", "Kargo Uçağı Al", "Compra Avión de Carga", "Купите самолёт", "貨物機を買おう", "购买货机"),
        new("so_questdata_mid_12_skill40_questtitle", "Unlock 40 Skills", "40 Yetenek Aç", "Desbloquea 40 Habilidades", "Откройте 40 навыков", "スキルを40個解放しよう", "解锁40个技能"),
        new("so_questdata_mid_13_spendcash5000_questtitle", "Spend $5,000", "$5.000 Harca", "Gasta $5,000", "Потратьте $5,000", "$5,000使おう", "花费 $5,000"),
        new("so_questdata_mid_14_spenddet150_questtitle", "Spend 150 Detergent", "150 Deterjan Harca", "Gasta 150 Detergente", "Потратьте 150 порошка", "洗剤を150個使おう", "消耗150份洗衣液"),
        new("so_questdata_tut_01_collect_questtitle", "Collect 10 Dirty Clothes", "10 Kirli Çamaşır Topla", "Recoge 10 Prendas Sucias", "Соберите 10 вещей", "汚れ物を10個集めよう", "收集10件脏衣服"),
        new("so_questdata_tut_02_earncash_questtitle", "Earn $150", "$150 Kazan", "Gana $150", "Заработайте $150", "$150稼ごう", "赚取 $150"),
        new("so_questdata_tut_02_wash_questtitle", "Wash 5 Clothes", "5 Çamaşır Yıka", "Lava 5 Prendas", "Постирайте 5 вещей", "洗濯物を5個洗おう", "清洗5件衣物"),
        new("so_questdata_tut_03_hire_questtitle", "Hire 1 Worker", "1 Çalışan Al", "Contrata 1 Trabajador", "Наймите 1 работника", "スタッフを1人雇おう", "雇佣1名员工"),
        new("so_questdata_tut_04_basket_questtitle", "Upgrade Basket", "Sepeti Büyüt", "Mejora la Cesta", "Улучшите корзину", "カゴを拡張しよう", "升级洗衣篮"),
        new("so_questdata_tut_04_buymachine_questtitle", "Buy a Washing Machine", "Çamaşır Makinesi Al", "Compra una Lavadora", "Купите стиральную машину", "洗濯機を買おう", "购买洗衣机"),
        new("so_questdata_tut_05_cleanfloor_questtitle", "Mop 3 Puddles", "3 Su Birikintisi Sil", "Limpia 3 Charcos", "Вытрите 3 лужи", "水たまりを3つ拭こう", "清理3处水渍"),
        new("so_questdata_tut_05_unlockfirstroom_questtitle", "Unlock a New Room", "Yeni Oda Aç", "Desbloquea una Sala", "Откройте новую комнату", "新しい部屋を解放しよう", "解锁新房间"),
        new("so_questdata_tut_06_repair_questtitle", "Fix 1 Broken Washer", "1 Bozuk Makine Onar", "Repara 1 Lavadora", "Почините 1 машину", "壊れた洗濯機を1台修理", "修理1台故障洗衣机"),
        new("so_questdata_tut_07_tree_questtitle", "Open Skill Tree", "Yetenek Ağacını Aç", "Abre Árbol de Habilidades", "Откройте древо навыков", "スキルツリーを開こう", "打开技能树"),
        new("so_questdata_tut_08_skilldirect_questtitle", "Unlock Direct Chute", "Doğrudan Aktarmayı Aç", "Desbloquea Envío Directo", "Откройте прямой заброс", "洗濯機直送を解放しよう", "解锁直达洗衣机"),
        new("so_questdata_tut_09_skillauto_questtitle", "Unlock Auto-Wash", "Otomatik Yıkamayı Aç", "Desbloquea Autolavado", "Откройте автостирку", "自動洗濯を解放しよう", "解锁自动洗涤"),

        // --- SKILL İSİM VE AÇIKLAMALARI (DOĞAL OYUN DİLİ) ---
        new("so_skilldata_aircraft_skillname", "Supply Drop", "İkmal Paketi", "Caja de Suministros", "Груз с парашютом", "補給物資ドロップ", "空投补给箱"),
        new("so_skilldata_aircraft_description", "Boosts the chance of dropping a giant parachute crate packed with dirty laundry.", "Ağzına kadar kirli çamaşır dolu dev paraşüt sandığı düşme şansını artırır.", "Aumenta la probabilidad de soltar una caja gigante llena de ropa sucia.", "Повышает шанс сброса огромного ящика с кучей грязного белья.", "大量の洗濯物が詰まった巨大補給箱の投下率がアップします。", "提高空投装满大量脏衣物的巨型补给箱的概率。"),
        new("so_skilldata_aircraftoilschance_skillname", "Oil Spill", "Motor Yağı", "Fuga de Aceite", "Утечка масла", "オイル漏れ", "机油泄漏"),
        new("so_skilldata_aircraftoilschance_description", "Plane engines drip black oil onto clothes, heavily staining them for huge detergent payouts.", "Uçak motorlarından damlayan yağ kıyafetleri fena kirletir; yıkayınca bol deterjan kazandırır.", "Los motores gotean aceite negro y manchan la ropa para dar mucho detergente.", "Двигатели капают маслом, сильно пачкая вещи ради щедрых наград порошка.", "エンジンから滴るオイルで服が真っ黒になり、洗濯時の洗剤報酬が激増します。", "飞机引擎滴落黑机油重度弄脏衣物，清洗时可获得海量洗衣液。"),
        new("so_skilldata_aircraftthrowspeed_skillname", "Turbo Engines", "Turbo Motorlar", "Motores Turbo", "Турбо-двигатели", "ターボエンジン", "涡轮加速"),
        new("so_skilldata_aircraftthrowspeed_description", "Speeds up plane flights so laundry drops across your shop way faster.", "Uçuşları hızlandırarak dükkana çok daha sık çamaşır yağmasını sağlar.", "Acelera los vuelos para soltar ropa mucho más rápido por todo el local.", "Ускоряет полёты самолёта, чтобы бельё сыпалось гораздо быстрее.", "飛行ペースが上がり、店内へより素早く洗濯物を投下します。", "加快飞机航速与频率，更快地向店内投放衣物。"),
        new("so_skilldata_autogarage_skillname", "Auto Garage Door", "Otomatik Garaj Kapısı", "Puerta Automática", "Автоворота гаража", "自動ガレージドア", "自动车库门"),
        new("so_skilldata_autogarage_description", "Opens the garage door automatically whenever the delivery truck arrives.", "Kargo aracı geldiğinde garaj kapısını otomatik açar; araç hiç beklemez.", "Abre la puerta automáticamente al llegar el camión para que no tenga que esperar.", "Автоматически открывает ворота при подъезде грузовика.", "トラックが到着すると自動でドアが開き、待ち時間がゼロになります。", "货车抵达时自动开启车库门，无需手动等待。"),
        new("so_skilldata_autowash_skillname", "Auto-Start", "Otomatik Başlatma", "Inicio Automático", "Автостарт стирки", "自動スタート", "自动启动"),
        new("so_skilldata_autowash_description", "Starts washing automatically the second a machine fills up.", "Makine dolduğu anda bekletmeden yıkamayı kendi başlatır.", "Inicia el lavado automáticamente en cuanto se llena la máquina.", "Запускает стирку автоматически, как только машина заполнится.", "洗濯機がいっぱいになった瞬間に自動で洗濯を開始します。", "洗衣机装满后立即自动开始洗涤。"),
        new("so_skilldata_babythrowerspeed_skillname", "Hyper Toddler", "Hiperaktif Bebek", "Bebé Hiperactivo", "Гиперактивный малыш", "わんぱくダッシュ", "淘气宝宝速投"),
        new("so_skilldata_babythrowerspeed_description", "Makes babies toss dirty clothes and diapers at a frantic pace.", "Bebeklerin etrafa çılgın bir hızla kirli çamaşır ve bez fırlatmasını sağlar.", "Hace que los bebés lancen ropa sucia y pañales a un ritmo frenético.", "Заставляет малышей швырять грязную одежду и подгузники в бешеном темпе.", "赤ちゃんが猛スピードで汚れた服やおむつを投げ散らかします。", "让宝宝以狂热的速度四处抛扔脏衣服和尿布。"),
        new("so_skilldata_briefincomemultiplier_skillname", "Silk Care", "İpek Dokunuş", "Cuidado de Seda", "Шёлковый уход", "シルクケア", "真丝护理"),
        new("so_skilldata_briefincomemultiplier_description", "Greatly boosts the cash earned from washed Underwear.", "Yıkanan iç çamaşırlarından kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar ropa interior.", "Значительно увеличивает доход от стирки нижнего белья.", "洗濯した下着の獲得金額が大幅にアップします。", "大幅提升洗净内衣的现金收益。"),
        new("so_skilldata_catapultspeed_skillname", "Catapult Overdrive", "Seri Mancınık", "Catapulta Turbo", "Разгон катапульты", "カタパルト強化", "弹射器超频"),
        new("so_skilldata_catapultspeed_description", "Cuts reload delay and launches laundry through the air much faster.", "Mancınığın bekleme süresini kısaltır ve çamaşırları çok daha hızlı fırlatır.", "Reduce la espera y lanza la ropa por los aires mucho más rápido.", "Сокращает задержку и гораздо быстрее перебрасывает бельё.", "発射間隔を短縮し、洗濯物をより高速で飛ばします。", "缩短装填延迟，让衣物以更快速度飞向目标。"),
        new("so_skilldata_crowpoopcount_skillname", "Crow Gang", "Karga Çetesi", "Bandada de Cuervos", "Стая ворон", "カラス軍団", "乌鸦帮"),
        new("so_skilldata_crowpoopcount_description", "Summons crows above the shop. Each level adds another crow!", "Dükkanın tepesine kargalar çeker. Her seviyede bir karga daha gelir!", "Atrae cuervos sobre el local. ¡Cada nivel suma un cuervo más!", "Привлекает ворон над прачечной. Каждый уровень добавляет ещё одну!", "店の上空にカラスを呼び寄せます。レベルごとに1羽増加！", "吸引乌鸦在店上空盘旋。每升一级增加一只乌鸦！"),
        new("so_skilldata_crowpooppotency_skillname", "Heavy Splat", "Süper Leke", "Mancha Pesada", "Мощный шлепок", "ヘビースプラット", "强力污渍"),
        new("so_skilldata_crowpooppotency_description", "Makes crow droppings stain clothes way more for extra detergent.", "Karga pisliğinin kıyafetleri çok daha fazla kirletmesini sağlar.", "Hace que los cuervos manchen mucho más la ropa para dar más detergente.", "Вороны пачкают одежду гораздо сильнее, принося больше порошка.", "カラスのフンによる汚れ量が大幅に増え、洗剤稼ぎが捗ります。", "乌鸦排泄物会更严重地弄脏衣物，带来更多洗衣液收益。"),
        new("so_skilldata_crowspeed_skillname", "Fast Metabolism", "Hızlı Sindirim", "Digestión Rápida", "Быстрый обмен", "高速代謝", "极速消化"),
        new("so_skilldata_crowspeed_description", "Crows drop messes onto your laundry floor much more often.", "Kargaların yerdeki çamaşırlara çok daha sık isabet ettirmesini sağlar.", "Los cuervos ensucian el suelo de la lavandería con mucha más frecuencia.", "Вороны гадят на пол прачечной гораздо чаще.", "カラスが床の洗濯物を汚す頻度が大幅にアップします。", "乌鸦更频繁地弄脏店里的衣物。"),
        new("so_skilldata_directtomachine_skillname", "Direct Chute", "Doğrudan Makineye", "Envío Directo", "Прямая подача", "洗濯機ダイレクト", "直达洗衣机"),
        new("so_skilldata_directtomachine_description", "Collected clothes fly straight into empty washers, skipping your basket.", "Topladığın çamaşırlar sepete uğramadan doğrudan boş makinelere uçar.", "La ropa recogida vuela directo a las lavadoras libres sin pasar por la cesta.", "Собранные вещи летят прямо в свободные машины, минуя корзину.", "集めた洗濯物がカゴを通らず、空いている洗濯機へ直接飛び込みます。", "收集的衣物跳过洗衣篮，直接飞入空闲洗衣机。"),
        new("so_skilldata_fanfly_skillname", "Wind Delivery", "Rüzgar Sevkiyatı", "Envío por Viento", "Ветряная доставка", "ウィンド配送", "强风自动传送"),
        new("so_skilldata_fanfly_description", "Dry clothes are automatically blown straight into the collection zone.", "Kuruyan kıyafetler rüzgarla otomatik olarak toplama alanına uçurulur.", "La ropa seca sale volando automáticamente directo a la zona de recogida.", "Высохшая одежда автоматически сдувается прямо в зону сбора.", "乾いた服がファンの風で自動的に回収エリアへ飛んでいきます。", "衣物一烘干便由强风自动吹入收集区。"),
        new("so_skilldata_fanskill_skillname", "Turbo Fans", "Güçlü Pervane", "Ventiladores Turbo", "Турбо-вентиляторы", "ターボファン", "强力风扇"),
        new("so_skilldata_fanskill_description", "Spins drying fans faster to dry wet laundry in record time.", "Vantilatörleri hızlandırarak ıslak çamaşırları çok daha çabuk kurutur.", "Gira los ventiladores más rápido para secar la ropa en tiempo récord.", "Ускоряет вентиляторы, позволяя сушить бельё в рекордные сроки.", "ファンの回転速度が上がり、濡れた洗濯物を素早く乾かします。", "提高风扇转速，以创纪录的速度烘干湿衣物。"),
        new("so_skilldata_girlthrowspeed_skillname", "Quick Toss", "Seri Atış", "Lanzamiento Rápido", "Быстрый бросок", "クイックトス", "疾速抛投"),
        new("so_skilldata_girlthrowspeed_description", "Makes the helper girl toss clothes across the floor much faster.", "Yardımcı kızın zemine çok daha hızlı kıyafet fırlatmasını sağlar.", "Hace que la ayudante lance ropa por el suelo mucho más rápido.", "Помощница раскидывает одежду по полу гораздо быстрее.", "アシスタントが床へ服を投げるスピードが大幅にアップします。", "让女助手以更快的速度向地面抛扔衣物。"),
        new("so_skilldata_grounddecay_skillname", "Freshness Shield", "Tazelik Kalkanı", "Escudo de Frescura", "Защита свежести", "鮮度キープ", "防消散保护"),
        new("so_skilldata_grounddecay_description", "Clothes stay on the floor much longer before despawning.", "Yerdeki çamaşırların kaybolmadan çok daha uzun süre kalmasını sağlar.", "La ropa aguanta mucho más tiempo en el suelo antes de desaparecer.", "Одежда лежит на полу гораздо дольше и не пропадает.", "床に落ちた服が消えるまでの時間が大幅に延びます。", "延长衣物在地面留存的时间，防止过快消失。"),
        new("so_skilldata_gumfrequency_skillname", "Rapid Chewer", "Seri Sakızcı", "Masticador Veloz", "Скоростной жеватель", "高速ガム噛み", "连环吐泡泡糖"),
        new("so_skilldata_gumfrequency_description", "Street kids blow and spit sticky bubblegum way faster.", "Çocuklar yapışkan sakızları çok daha seri şişirip fırlatır.", "Los niños mastican y escupen chicles pegajosos mucho más rápido.", "Ребята жуют и выплёвывают липкую жвачку гораздо быстрее.", "悪ガキたちが粘着ガムをハイペースで吐き散らかします。", "小孩们更快地嚼吹并吐出粘性泡泡糖。"),
        new("so_skilldata_gumpotency_skillname", "Mega Bubble", "Dev Balon", "Mega Burbuja", "Мега-жвачка", "メガバブル", "巨型泡泡糖"),
        new("so_skilldata_gumpotency_description", "Bigger bubblegum splatters add way more dirtiness on hit.", "Daha büyük sakızlar isabet ettiği çamaşırı çok daha fazla kirletir.", "Los chicles más grandes ensucian mucho más la ropa al impactar.", "Большая жвачка сильнее пачкает одежду при попадании.", "巨大なガムが命中時の汚れ量を大幅にアップさせます。", "更大的泡泡糖击中衣物时会大幅增加脏污值。"),
        new("so_skilldata_gumthrower_skillname", "Street Kids", "Sokak Çetesi", "Pandilla Traviesa", "Уличная банда", "いたずらキッズ", "捣蛋小队"),
        new("so_skilldata_gumthrower_description", "Brings in kids to spit sticky gum on the floor. More kids per level!", "Yere sakız yapıştırmaları için çocuklar çağırır. Her seviyede bir çocuk daha!", "Trae niños para escupir chicle en el suelo. ¡Un niño más por nivel!", "Приводит ребят плевать жвачкой на пол. Больше детей с каждым уровнем!", "床にガムを吐き散らす子供を呼びます。レベルごとに人数増加！", "吸引小孩在地板上吐粘性泡泡糖。每升一级增加一人！"),
        new("so_skilldata_hatmultiplier_skillname", "Hat Restoration", "Şapka Bakımı", "Restauración de Sombreros", "Реставрация шляп", "ハットケア", "礼帽翻新"),
        new("so_skilldata_hatmultiplier_description", "Greatly boosts the cash earned from washed Hats.", "Yıkanan şapkalardan kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar sombreros.", "Значительно увеличивает доход от стирки шляп.", "洗濯した帽子の獲得金額が大幅にアップします。", "大幅提升洗净帽子的现金收益。"),
        new("so_skilldata_incomemultiplier_skillname", "Golden Suds", "Altın Köpük", "Espuma Dorada", "Золотая пена", "ゴールデン泡", "黄金泡沫"),
        new("so_skilldata_incomemultiplier_description", "Multiplies the cash earned from every finished wash cycle.", "Tamamlanan her yıkamadan kazanılan toplam parayı katlar.", "Multiplica el dinero ganado en cada ciclo de lavado completado.", "Умножает денежный доход от каждого завершённого цикла стирки.", "洗濯完了時に得られる合計金額に倍率がかかります。", "使每次完成洗涤赚取的总现金成倍增加。"),
        new("so_skilldata_ironauto_skillname", "Auto-Ironing", "Otomatik Ütü", "Autoplanchado", "Автоглажка", "オートアイロン", "自动熨烫"),
        new("so_skilldata_ironauto_description", "Idle irons automatically glide over and press clean clothes.", "Boştaki ütüler temiz çamaşırların üzerine kayıp kendiliğinden ütüler.", "Las planchas libres se deslizan y planchan la ropa limpia automáticamente.", "Свободные утюги сами находят и гладят чистое бельё.", "空いているアイロンが自動で服の上を滑ってプレスします。", "空闲熨斗会自动滑向干净衣物进行熨烫。"),
        new("so_skilldata_ironingspeed_skillname", "Quick Press", "Hızlı Ütüleme", "Planchado Exprés", "Быстрая глажка", "クイックプレス", "急速熨烫"),
        new("so_skilldata_ironingspeed_description", "Shortens ironing time across 5 levels. Instant press at Level 5!", "5 seviyede ütüleme süresini kısaltır. Seviye 5'te tek dokunuşta ütüler!", "Acorta el planchado en 5 niveles. ¡Al nivel 5 plancha al instante!", "Сокращает время глажки на 5 уровнях. На 5-м уровне — мгновенно!", "5段階でアイロン時間を短縮。レベル5では一瞬で完了！", "在5个等级内缩短熨烫时间，5级即可瞬间熨平！"),
        new("so_skilldata_ironquality_skillname", "Crisp Finish", "Kusursuz Ütü", "Acabado Impecable", "Идеальная стрелка", "パリッと仕上げ", "精工熨烫"),
        new("so_skilldata_ironquality_description", "Boosts garment quality score with every rank across 5 levels.", "5 seviye boyunca ütülenen kıyafetlerin kalite puanını artırır.", "Aumenta la puntuación de calidad de la ropa en 5 niveles.", "Повышает оценку качества одежды на 5 уровнях.", "5段階でプレスした衣類の品質スコアを引き上げます。", "在5个等级内提升熨烫衣物的品质评分。"),
        new("so_skilldata_ironspeed_skillname", "Featherweight Iron", "Hafif Ütü", "Plancha Ligera", "Лёгкий утюг", "軽量アイロン", "轻巧熨斗"),
        new("so_skilldata_ironspeed_description", "Makes the iron glide much faster when dragging with your mouse.", "Fareyle sürüklerken ütünün çok daha akıcı ve hızlı kaymasını sağlar.", "Hace que la plancha se deslice mucho más rápido al arrastrarla.", "Утюг скользит гораздо быстрее при перетаскивании мышью.", "マウス操作時のアイロンの滑りが大幅に軽くなります。", "降低阻力，让鼠标拖动熨斗滑行得更快。"),
        new("so_skilldata_laundryflyspeed_skillname", "Air Express", "Hava Kargo", "Vuelo Rápido", "Быстрый полёт", "エアエクスプレス", "疾风飞送"),
        new("so_skilldata_laundryflyspeed_description", "Collected laundry flies to your basket or washer way faster.", "Toplanan çamaşırların sepete veya makineye uçuş hızını artırır.", "La ropa recogida vuela mucho más rápido hacia la cesta o lavadora.", "Собранное бельё летит в корзину или машину гораздо быстрее.", "回収された洗濯物がカゴや洗濯機へ飛ぶスピードが上がります。", "收集的衣物以更快的速度飞向洗衣篮或洗衣机。"),
        new("so_skilldata_laundrythrower_skillname", "Laundry Generator", "Çamaşır Üreteci", "Generador de Ropa", "Генератор белья", "洗濯物メーカー", "衣物制造机"),
        new("so_skilldata_laundrythrower_description", "Builds up to 3 machines that shoot endless dirty laundry onto the floor.", "Zemine durmadan kirli çamaşır fırlatan 3 adede kadar makine kurar.", "Construye hasta 3 máquinas que disparan ropa sucia sin parar al suelo.", "Строит до 3 машин, бесконечно выстреливающих грязное бельё на пол.", "床に無限の汚れ物を射出するマシンを最大3台まで設置します。", "建造最多3台机器，源源不断地向地面发射脏衣服。"),
        new("so_skilldata_laundrythrowerdirtiness_skillname", "Sludge Injector", "Ekstra Kirletici", "Inyector de Lodo", "Грязевой инжектор", "ヘドロ注入", "重污染色器"),
        new("so_skilldata_laundrythrowerdirtiness_description", "Makes generated clothes dirtier for much bigger detergent rewards.", "Üretilen çamaşırları ekstra kirleterek yıkama başına daha çok deterjan verir.", "Ensucia más la ropa generada para dar mayores recompensas de detergente.", "Делает создаваемое бельё грязнее ради крупных наград порошка.", "生成される洗濯物の汚れ度を高め、洗剤報酬を増やします。", "让制造出的衣物更脏，清洗时产出更多洗衣液。"),
        new("so_skilldata_laundrythrowerinterval_skillname", "Rapid Spawner", "Seri Üretim", "Producción Rápida", "Быстрый выпуск", "高速生産", "极速产出"),
        new("so_skilldata_laundrythrowerinterval_description", "Boosts the generator's firing rate so dirty clothes pile up faster.", "Üreticinin atış sıklığını artırarak çamaşırların daha hızlı birikmesini sağlar.", "Aumenta la cadencia del generador para acumular ropa más rápido.", "Увеличивает темп выброса, чтобы бельё копилось быстрее.", "製造機の射出ペースを上げ、洗濯物がより速く溜まります。", "提升制造机发射频率，让脏衣服更快堆积。"),
        new("so_skilldata_machinearmor_skillname", "Reinforced Parts", "Sağlam Parçalar", "Piezas Reforzadas", "Усиленные детали", "強化パーツ", "加固零件"),
        new("so_skilldata_machinearmor_description", "Cuts breakdown chance by 20% per level. Washers NEVER break at Level 5!", "Seviye başına arıza riskini %20 azaltır. Seviye 5'te makineler ASLA bozulmaz!", "Reduce el riesgo de avería un 20% por nivel. ¡Al nivel 5 NUNCA se rompen!", "Снижает шанс поломки на 20% за уровень. На 5-м уровне машины НЕ ломаются!", "レベルごとに故障率を20%軽減。レベル5で一切故障しなくなります！", "每级降低20%故障率，5级时洗衣机永不损坏！"),
        new("so_skilldata_machineclone_skillname", "Extra Washer", "İkinci Makine", "Lavadora Extra", "Вторая машина", "追加洗濯機", "双倍洗衣机"),
        new("so_skilldata_machineclone_description", "Unlocks an extra washing machine to double your washing capacity.", "Yıkama kapasiteni ikiye katlamak için ek bir çamaşır makinesi açar.", "Desbloquea una lavadora adicional para duplicar tu capacidad de lavado.", "Открывает дополнительную стиральную машину, удваивая мощность.", "追加の洗濯機を1台解放し、処理能力が2倍になります。", "解锁一台额外的洗衣机，使洗涤吞吐量翻倍。"),
        new("so_skilldata_machinespeed_skillname", "Turbo Spin", "Turbo Sıkma", "Centrifugado Turbo", "Турбо-отжим", "ターボスピン", "涡轮快洗"),
        new("so_skilldata_machinespeed_description", "Cuts wash cycle time dramatically. Turns washers into jet engines at max!", "Yıkama süresini ciddi oranda kısaltır. Son seviyede makineyi uçurur!", "Reduce drásticamente el tiempo de lavado. ¡Vuela al nivel máximo!", "Резко сокращает время стирки. На макс. уровне работает как турбина!", "洗濯時間を大幅に短縮。最大レベルでは爆速で洗い上げます！", "大幅缩短洗涤时间，满级时如喷气引擎般飞速运转！"),
        new("so_skilldata_magnet_skillname", "Laundry Magnet", "Çamaşır Mıknatısı", "Imán de Ropa", "Магнит для белья", "洗濯物マグネット", "衣物磁铁"),
        new("so_skilldata_magnet_description", "Automatically pulls nearby dirty clothes toward your cursor.", "Yakındaki kirli çamaşırları otomatik olarak imlecine doğru çeker.", "Atrae automáticamente la ropa sucia cercana hacia tu cursor.", "Автоматически притягивает ближайшее грязное бельё к курсору.", "近くの汚れた洗濯物をカーソルへ自動的に引き寄せます。", "自动将附近的脏衣服吸附到鼠标光标处。"),
        new("so_skilldata_maxgroundlimit_skillname", "Bigger Floor", "Geniş Zemin", "Suelo Ampliado", "Больше места", "フロア拡張", "地面扩容"),
        new("so_skilldata_maxgroundlimit_description", "Expands floor capacity up to 1,000 items so workers never stop.", "Zemin kapasitesini 1.000 eşyaya çıkararak çalışanların durmasını önler.", "Amplía el espacio del suelo hasta 1,000 prendas para que nadie pare.", "Расширяет вместимость пола до 1,000 вещей, чтобы работа не вставала.", "床の許容量を最大1,000個まで広げ、スタッフが詰まらないようにします。", "将地面容量扩展至1,000件，确保工人永不停歇。"),
        new("so_skilldata_moneytshirtchance_skillname", "Shop Efficiency", "Dükkan Verimi", "Eficiencia del Local", "Эффективность прачечной", "ショップ効率アップ", "店铺效率提升"),
        new("so_skilldata_moneytshirtchance_description", "Boosts overall laundromat efficiency.", "Dükkanın genel çalışma verimini artırır.", "Mejora la eficiencia general de la lavandería.", "Повышает общую эффективность прачечной.", "ランドリー全体の作業効率を引き上げます。", "提升洗衣店整体运营效率。"),
        new("so_skilldata_packagingmachinespeed_skillname", "Fast Packaging", "Seri Paketleme", "Empaquetado Veloz", "Быстрая упаковка", "高速梱包", "极速打包"),
        new("so_skilldata_packagingmachinespeed_description", "Speeds up intake, pressing, and box output on the packaging line.", "Paketleme hattında kıyafet alımını, preslemeyi ve kutu çıkışını hızlandırır.", "Acelera la entrada, el prensado y la salida de cajas en la empacadora.", "Ускоряет приём, прессование и выдачу коробок на линии упаковки.", "梱包ラインの取り込み・プレス・箱出しのすべてを高速化します。", "加快打包线的接收、压制与出箱速度。"),
        new("so_skilldata_pantincomemultiplier_skillname", "Denim Care", "Kot Bakımı", "Cuidado de Mezclilla", "Уход за джинсами", "デニムケア", "牛仔精洗"),
        new("so_skilldata_pantincomemultiplier_description", "Greatly boosts the cash earned from washed Pants.", "Yıkanan pantolonlardan kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar pantalones.", "Значительно увеличивает доход от стирки брюк.", "洗濯したズボンの獲得金額が大幅にアップします。", "大幅提升洗净裤子的现金收益。"),
        new("so_skilldata_pillowincomemultiplier_skillname", "Fluffy Pillows", "Yumuşak Yastık", "Almohadas Esponjosas", "Пышные подушки", "ふわふわ枕ケア", "蓬松枕头护理"),
        new("so_skilldata_pillowincomemultiplier_description", "Greatly boosts the cash earned from washed Pillows.", "Yıkanan yastıklardan kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar almohadas.", "Значительно увеличивает доход от стирки подушек.", "洗濯した枕の獲得金額が大幅にアップします。", "大幅提升洗净枕头的现金收益。"),
        new("so_skilldata_robotcleaning_skillname", "Mop Module", "Paspas Modülü", "Módulo de Limpieza", "Модуль уборки", "お掃除モジュール", "拖地模块"),
        new("so_skilldata_robotcleaning_description", "Worker bots mop up muddy puddles whenever there's no laundry to grab.", "Toplanacak çamaşır yokken yardımcı botlar yerdeki su birikintilerini siler.", "Los bots limpian los charcos del suelo cuando no hay ropa que recoger.", "Боты вытирают лужи на полу, когда вокруг нет белья.", "洗濯物がない間、ボットが床の水たまりを自動で拭き掃除します。", "没有衣物可收集时，机器人会主动清理地面水渍。"),
        new("so_skilldata_shortincomemultiplier_1_skillname", "Skirt Care", "Etek Bakımı", "Cuidado de Faldas", "Уход за юбками", "スカートケア", "裙装护理"),
        new("so_skilldata_shortincomemultiplier_1_description", "Greatly boosts the cash earned from washed Skirts.", "Yıkanan eteklerden kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar faldas.", "Значительно увеличивает доход от стирки юбок.", "洗濯したスカートの獲得金額が大幅にアップします。", "大幅提升洗净裙子的现金收益。"),
        new("so_skilldata_shortincomemultiplier_skillname", "Shorts Care", "Şort Bakımı", "Cuidado de Shorts", "Уход за шортами", "ショーツケア", "短裤护理"),
        new("so_skilldata_shortincomemultiplier_description", "Greatly boosts the cash earned from washed Shorts.", "Yıkanan şortlardan kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar pantalones cortos.", "Значительно увеличивает доход от стирки шорт.", "洗濯したショートパンツの獲得金額が大幅にアップします。", "大幅提升洗净短裤的现金收益。"),
        new("so_skilldata_skill_critcash_skillname", "Double Cash", "Çifte Kazanç", "Doble Efectivo", "Двойной куш", "ダブルキャッシュ", "双倍暴击"),
        new("so_skilldata_skill_critcash_description", "Grants a chance to earn 2x cash when collecting or washing laundry.", "Çamaşır toplarken veya yıkarken iki kat para kazanma şansı verir.", "Otorga probabilidad de ganar el doble de dinero al recoger o lavar ropa.", "Даёт шанс получить двойные деньги при сборе или стирке белья.", "洗濯物の回収時や洗濯時に2倍のお金を獲得するチャンスが生まれます。", "收集或清洗衣物时有几率获得双倍现金。"),
        new("so_skilldata_skill_instantwash_skillname", "Instant Wash", "Anında Yıkama", "Lavado Instantáneo", "Мгновенная стирка", "瞬間ウォッシュ", "瞬间洗涤"),
        new("so_skilldata_skill_instantwash_description", "Gives washing machines a chance to finish their cycle instantly.", "Makinelere yıkama işlemini beklemeden anında bitirme şansı verir.", "Da a las lavadoras la probabilidad de terminar su ciclo al instante.", "Даёт стиральным машинам шанс завершить стирку мгновенно.", "洗濯機が待機時間ゼロで洗濯を完了させるチャンスが生まれます。", "使洗衣机有几率瞬间完成洗涤循环。"),
        new("so_skilldata_socksmultiplier_skillname", "Sock Care", "Çorap Bakımı", "Cuidado de Calcetines", "Уход за носками", "ソックスケア", "袜品护理"),
        new("so_skilldata_socksmultiplier_description", "Greatly boosts the cash earned from washed Socks.", "Yıkanan çoraplardan kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar calcetines.", "Значительно увеличивает доход от стирки носков.", "洗濯した靴下の獲得金額が大幅にアップします。", "大幅提升洗净袜子的现金收益。"),
        new("so_skilldata_tigerpostincomemultiplier_skillname", "Luxury Fur Care", "Özel Kürk Bakımı", "Cuidado de Pieles", "Уход за мехом", "高級毛皮ケア", "珍稀毛皮护理"),
        new("so_skilldata_tigerpostincomemultiplier_description", "Skyrockets the cash payout of rare Tiger Pelts.", "Nadir kaplan postlarından kazanılan parayı zirveye taşır.", "Dispara las ganancias obtenidas por las raras pieles de tigre.", "Взвинчивает доход от редких тигровых шкур.", "レアなトラの毛皮の獲得金額が跳ね上がります。", "让稀有虎皮的现金收益大幅飙升。"),
        new("so_skilldata_tigerthrowspeed_skillname", "Wild Instinct", "Vahşi İçgüdü", "Instinto Salvaje", "Дикий инстинкт", "ワイルド本能", "野性本能"),
        new("so_skilldata_tigerthrowspeed_description", "Makes tigers drop rare pelts at a much faster pace.", "Kaplanların çok daha sık nadir post bırakmasını sağlar.", "Hace que los tigres suelten pieles raras mucho más rápido.", "Заставляет тигров сбрасывать редкие шкуры гораздо чаще.", "トラがレアな毛皮を落とすペースが大幅にアップします。", "让老虎更频繁地掉落稀有虎皮。"),
        new("so_skilldata_transfermachinecapacity_skillname", "Bigger Hopper", "Geniş Hazne", "Tolva Ampliada", "Большой бункер", "大容量ホッパー", "大容量储料斗"),
        new("so_skilldata_transfermachinecapacity_description", "Expands transfer storage so clothes never jam during rushes.", "Aktarma haznesini büyüterek yoğun anlarda tıkanmayı önler.", "Amplía la tolva de envío para evitar atascos en horas pico.", "Расширяет бункер передачи, предотвращая заторы в пик нагрузки.", "転送ホッパーの容量を増やし、混雑時の詰まりを防ぎます。", "扩大传输储料斗容量，防止高峰期堵塞。"),
        new("so_skilldata_transfermachinespeed_skillname", "High-Speed Chute", "Hızlı Aktarma", "Conducto Veloz", "Скоростной жёлоб", "高速シュート", "高速传输管道"),
        new("so_skilldata_transfermachinespeed_description", "Moves clothes through transfer tubes much faster.", "Çamaşırların aktarma borularından çok daha hızlı geçmesini sağlar.", "Mueve la ropa por los tubos de transferencia mucho más rápido.", "Гораздо быстрее переправляет бельё по трубам.", "転送チューブ内の衣類移動スピードが大幅に上がります。", "大幅提升衣物在传输管道中的输送速度。"),
        new("so_skilldata_truckspeed_skillname", "Express Truck", "Hızlı Kargo", "Camión Exprés", "Быстрый грузовик", "エクスプレス便", "特快货车"),
        new("so_skilldata_truckspeed_description", "Increases truck speed by up to 80% and cuts loading delays.", "Kargo aracını %80'e kadar hızlandırır ve bekleme sürelerini kısaltır.", "Aumenta la velocidad del camión hasta un 80% y reduce esperas.", "Ускоряет грузовик до 80% и сокращает время погрузки.", "トラックの移動速度が最大80%上昇し、待機時間を短縮します。", "最高提升货车80%速度并大幅减少装卸等待时间。"),
        new("so_skilldata_trucpayoutquality_skillname", "Better Contracts", "Kârlı Sözleşme", "Mejores Contratos", "Выгодные контракты", "優良配送契約", "高额货运合同"),
        new("so_skilldata_trucpayoutquality_description", "Cuts shipping fees across 5 levels to maximize your truck payouts.", "5 seviyede nakliye kesintilerini azaltarak teslimat kazancını artırır.", "Reduce las comisiones de envío en 5 niveles para maximizar ganancias.", "Снижает комиссию за доставку на 5 уровнях, повышая прибыль.", "5段階で配送手数料を削減し、トラック出荷の報酬を最大化します。", "在5个等级内逐步减免运费扣成，最大化货车交付收益。"),
        new("so_skilldata_tshirtmultiplier_skillname", "T-Shirt Care", "Tişört Bakımı", "Cuidado de Camisetas", "Уход за футболками", "Tシャツケア", "T恤护理"),
        new("so_skilldata_tshirtmultiplier_description", "Greatly boosts the cash earned from washed T-Shirts.", "Yıkanan tişörtlerden kazanılan parayı ciddi oranda artırır.", "Aumenta mucho el dinero ganado por lavar camisetas.", "Значительно увеличивает доход от стирки футболок.", "洗濯したTシャツの獲得金額が大幅にアップします。", "大幅提升洗净T恤的现金收益。"),
        new("so_skilldata_washingmachineupgrade_skillname", "Mega Drum", "Dev Kazan", "Tambor Gigante", "Мега-барабан", "メガドラム", "超大容量滚筒"),
        new("so_skilldata_washingmachineupgrade_description", "Expands washer capacity from 5 up to 150 clothes per load.", "Tek seferde yıkanan çamaşır kapasitesini 150'ye kadar çıkarır.", "Amplía la capacidad de lavado de 5 hasta 150 prendas por carga.", "Увеличивает вместимость машины с 5 до 150 вещей за загрузку.", "1回に洗える容量を5個から最大150個まで拡張します。", "将单次洗涤容量从5件扩展至最多150件。"),
        new("so_skilldata_workerthrowspeed_skillname", "Worker Hustle", "Çalışan Hızı", "Ritmo de Trabajo", "Бодрый темп", "スタッフ加速", "工人干劲"),
        new("so_skilldata_workerthrowspeed_description", "Boosts human workers' throwing speed across the shop.", "Çalışanların çamaşır atış hızını ciddi oranda artırır.", "Aumenta mucho la velocidad de lanzamiento de los trabajadores.", "Значительно повышает скорость бросков работников.", "スタッフの洗濯物投げスピードが大幅にアップします。", "大幅提升工人的抛扔速度。"),

        // --- KOD İÇİ DİNAMİK METİNLER ---
        new("code_basketmanager", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}"),
        new("code_dryerroommanager", "Dryer Storage: {0}", "Kurutma Deposu: {0}", "Secadora: {0}", "Сушилка: {0}", "乾燥保管: {0}", "烘干库存: {0}"),
        new("code_floordirtmanager", "DIRT: {0}%", "KİR: %{0}", "SUCIEDAD: {0}%", "ГРЯЗЬ: {0}%", "汚れ: {0}%", "脏污: {0}%"),
        new("code_gamemanagerui", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}"),
        new("code_gamemanagerui_2", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}"),
        new("code_gamemanagerui_3", "${0}", "${0}", "${0}", "${0}", "${0}", "${0}"),
        new("code_gamemanagerui_4", "{0}", "{0}", "{0}", "{0}", "{0}", "{0}"),
        new("code_gamemanagerui_5", "Collected: {0}", "Toplanan: {0}", "Recogido: {0}", "Собрано: {0}", "回収数: {0}", "已收集: {0}"),
        new("code_gamemanagerui_6", "XP: {0}", "TP: {0}", "EXP: {0}", "ОПЫТ: {0}", "XP: {0}", "经验: {0}"),
        new("code_gamemanagerui_7", "${0}", "${0}", "${0}", "${0}", "${0}", "${0}"),
        new("code_gamemanagerui_8", "All Unlocked!", "Hepsi Açık!", "¡Todo Abierto!", "Всё открыто!", "すべて解放！", "已全解锁！"),
        new("code_gamemanagerui_9", "MAX", "MAKS", "MÁX", "МАКС", "MAX", "满级"),
        new("code_gamemanagerui_10", "LOCKED", "KİLİTLİ", "BLOQUEADO", "ЗАКРЫТО", "ロック", "未解锁"),
        new("code_gamemanagerui_11", "ROOM LOCKED", "ODA KİLİTLİ", "SALA CERRADA", "ЗАКРЫТО", "部屋未解放", "房间未解锁"),
        new("code_gamemanagerui_12", "OWNED", "ALINDI", "ADQUIRIDO", "КУПЛЕНО", "取得済", "已拥有"),
        new("code_gamemanagerui_13", "New!\n{0}", "Yeni!\n{0}", "¡Nuevo!\n{0}", "Новое!\n{0}", "新着！\n{0}", "新解锁！\n{0}"),
        new("code_gamemanagerui_14", "Need\n${0}", "Gereken\n${0}", "Falta\n${0}", "Нужно\n${0}", "不足\n${0}", "需要\n${0}"),
        new("code_goldenlaundrymanager", "FRENZY! {0:F1}s", "ÇILGINLIK! {0:F1}sn", "¡FRENESÍ! {0:F1}s", "БЕЗУМИЕ! {0:F1}с", "フィーバー！ {0:F1}秒", "狂热时刻！ {0:F1}秒"),
        new("code_machinesequentialupgrade", "<b>Washer</b>\n<color=yellow>MAXED!</color>", "<b>Makine</b>\n<color=yellow>MAKS!</color>", "<b>Lavadora</b>\n<color=yellow>¡MÁX!</color>", "<b>Машина</b>\n<color=yellow>МАКС!</color>", "<b>洗濯機</b>\n<color=yellow>MAX！</color>", "<b>洗衣机</b>\n<color=yellow>已满级！</color>"),
        new("code_machinesequentialupgrade_2", "<b>{0}</b>\n<color=yellow>Special</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Özel</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Especial</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Особое</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>特殊</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>特殊</color>\n<color=green>${1}</color>"),
        new("code_machinesequentialupgrade_3", "<b>{0}</b>\nLv {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nSv {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nNv {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nУр {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nLv {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nLv {1}/{2}\n<color=green>${3}</color>"),
        new("code_machinesequentialupgrade_4", "<b>{0}</b>\n<color=red>NO CASH!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>YETERSİZ!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>¡FALTA!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>МАЛО!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>資金不足！</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>资金不足！</color>\n<color=red>${1}</color>"),
        new("code_newlaundrybutton", "All Clothes\n<color=yellow>UNLOCKED!</color>", "Tüm Çamaşırlar\n<color=yellow>AÇIK!</color>", "Toda la Ropa\n<color=yellow>¡ABIERTA!</color>", "Всё бельё\n<color=yellow>ОТКРЫТО!</color>", "全アイテム\n<color=yellow>解放済！</color>", "所有衣物\n<color=yellow>已解锁！</color>"),
        new("code_newlaundrybutton_2", "Unlock: <b>{0}</b>\n<color=green>${1}</color>", "Aç: <b>{0}</b>\n<color=green>${1}</color>", "Abrir: <b>{0}</b>\n<color=green>${1}</color>", "Открыть: <b>{0}</b>\n<color=green>${1}</color>", "解放: <b>{0}</b>\n<color=green>${1}</color>", "解锁: <b>{0}</b>\n<color=green>${1}</color>"),
        new("code_newlaundrybutton_3", "<color=green>Unlocked!</color>\n<b>{0}</b>", "<color=green>Açıldı!</color>\n<b>{0}</b>", "<color=green>¡Abierto!</color>\n<b>{0}</b>", "<color=green>Открыто!</color>\n<b>{0}</b>", "<color=green>解放済！</color>\n<b>{0}</b>", "<color=green>已解锁！</color>\n<b>{0}</b>"),
        new("code_newlaundrybutton_4", "Need\n<color=white>${0}</color>", "Gereken\n<color=white>${0}</color>", "Falta\n<color=white>${0}</color>", "Нужно\n<color=white>${0}</color>", "不足\n<color=white>${0}</color>", "需要\n<color=white>${0}</color>"),
        new("code_packagingmachine", "{0} (LOCKED)", "{0} (KİLİTLİ)", "{0} (CERRADO)", "{0} (ЗАКРЫТО)", "{0} (ロック中)", "{0} (未解锁)"),
        new("code_packagingmachine_2", "{0}/{1} (FULL)", "{0}/{1} (DOLU)", "{0}/{1} (LLENO)", "{0}/{1} (ПОЛНО)", "{0}/{1} (満杯)", "{0}/{1} (已满)"),
        new("code_randomupgrade", "ALL MAX!", "HEPSİ MAKS!", "¡TODO AL MÁX!", "ВСЁ МАКС!", "すべてMAX！", "全部满级！"),
        new("code_randomupgrade_2", "{0} +1", "{0} +1", "{0} +1", "{0} +1", "{0} +1", "{0} +1"),
        new("code_roomunlockzone", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}"),
        new("code_washingmachine", "<color=yellow>READY!</color>", "<color=yellow>HAZIR!</color>", "<color=yellow>¡LISTO!</color>", "<color=yellow>ГОТОВО!</color>", "<color=yellow>完了！</color>", "<color=yellow>完成！</color>"),
        new("code_washingmachine_2", "{0:F1}s", "{0:F1}sn", "{0:F1}s", "{0:F1}с", "{0:F1}秒", "{0:F1}秒"),
        new("code_washingmachine_3", "<color=red>BROKEN</color>", "<color=red>BOZUK</color>", "<color=red>ROTO</color>", "<color=red>СЛОМАНО</color>", "<color=red>故障</color>", "<color=red>损坏</color>"),
        new("code_skilltreegraphtooltip1", "Level {0}/{1}", "Seviye {0}/{1}", "Nivel {0}/{1}", "Уровень {0}/{1}", "レベル {0}/{1}", "等级 {0}/{1}"),
        new("code_skilltreegraphtooltip1_2", "<color=#00FF66>MAX LEVEL</color>", "<color=#00FF66>MAKS SEVİYE</color>", "<color=#00FF66>NIVEL MÁX</color>", "<color=#00FF66>МАКС. УРОВЕНЬ</color>", "<color=#00FF66>最大レベル</color>", "<color=#00FF66>已满级</color>"),
        new("code_skilltreegraphtooltip1_3", "<color=#FF3333>Unlock {0} First!</color>", "<color=#FF3333>Önce {0} Aç!</color>", "<color=#FF3333>¡Abre {0} Primero!</color>", "<color=#FF3333>Сначала откройте {0}!</color>", "<color=#FF3333>先に{0}を解放！</color>", "<color=#FF3333>请先解锁 {0}！</color>"),
        new("code_skilltreegraphtooltip1_4", "<color=#FF3333>LOCKED</color>", "<color=#FF3333>KİLİTLİ</color>", "<color=#FF3333>BLOQUEADO</color>", "<color=#FF3333>ЗАКРЫТО</color>", "<color=#FF3333>ロック中</color>", "<color=#FF3333>未解锁</color>"),
        new("code_skilltreegraphtooltip1_5", "<color={0}>{1}</color>", "<color={0}>{1}</color>", "<color={0}>{1}</color>", "<color={0}>{1}</color>", "<color={0}>{1}</color>", "<color={0}>{1}</color>"),

        // --- EKSTRA DİNAMİK İFADELER ---
        new("ui_quest_claim", "CLAIM!", "AL!", "¡COBRAR!", "ЗАБРАТЬ!", "受取！", "领取！"),
        new("popup_dried", "DRIED!", "KURUDU!", "¡SECO!", "СУХО!", "乾燥！", "已烘干！"),
        new("popup_instant_wash", "INSTANT!", "ANINDA!", "¡AL INSTANTE!", "МГНОВЕННО!", "瞬間完了！", "瞬间完成！"),
        new("popup_detergent", "+{0} Detergent", "+{0} Deterjan", "+{0} Detergente", "+{0} Порошок", "+{0} 洗剤", "+{0} 洗衣液"),
        new("room_unlock_first", "Unlock {0} First", "Önce {0} Aç", "Abre {0} Primero", "Сначала откройте {0}", "先に{0}を解放", "请先解锁 {0}"),
        new("room_cond_machines", "Washers: {0}/{1}", "Makineler: {0}/{1}", "Lavadoras: {0}/{1}", "Машины: {0}/{1}", "洗濯機: {0}/{1}", "洗衣机: {0}/{1}"),
        new("room_cond_workers", "Workers: {0}/{1}", "Çalışanlar: {0}/{1}", "Empleados: {0}/{1}", "Работники: {0}/{1}", "スタッフ: {0}/{1}", "员工: {0}/{1}"),
        new("room_cond_skills", "Skills: {0}/{1}", "Yetenekler: {0}/{1}", "Habilidades: {0}/{1}", "Навыки: {0}/{1}", "スキル: {0}/{1}", "技能: {0}/{1}"),
        new("room_cond_washed", "Washed: {0}/{1}", "Yıkanan: {0}/{1}", "Lavado: {0}/{1}", "Выстирано: {0}/{1}", "洗濯数: {0}/{1}", "已清洗: {0}/{1}")
    };

    [MenuItem("Tools/Localization/1. Tüm 6 Dil Dosyasını Oluştur (EN, TR, ES, RU, JA, ZH)")]
    public static void BuildAllSixLanguageFiles()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "Localization");

        var langs = new[] { "en", "tr", "es", "ru", "ja", "zh" };
        var uniqueChars = new HashSet<char>();

        for (int l = 0; l < langs.Length; l++)
        {
            string code = langs[l];
            var file = new LocalizationManager.LocalizationFile();

            for (int i = 0; i < Database.Length; i++)
            {
                Row r = Database[i];
                string val = code switch
                {
                    "en" => r.en,
                    "tr" => r.tr,
                    "es" => r.es,
                    "ru" => r.ru,
                    "ja" => r.ja,
                    "zh" => r.zh,
                    _ => r.en
                };

                file.entries.Add(new LocalizationManager.LocalizationEntry { key = r.k, value = val });

                foreach (char c in val)
                {
                    if (!char.IsControl(c)) uniqueChars.Add(c);
                }
            }

            string json = JsonUtility.ToJson(file, true);
            File.WriteAllText($"{OutputFolder}/{code}.json", json, new UTF8Encoding(false));
        }

        var sortedChars = new List<char>(uniqueChars);
        sortedChars.Sort();
        File.WriteAllText($"{OutputFolder}/_all_languages_unique_chars.txt", new string(sortedChars.ToArray()), new UTF8Encoding(false));

        AssetDatabase.Refresh();
        Debug.Log($"<color=green><b>[LOCALIZATION]</b></color> Doğal yerelleştirmeli 6 dil dosyası ve <b>_all_languages_unique_chars.txt</b> ({sortedChars.Count} karakter) oluşturuldu!");
    }

    [MenuItem("Tools/Localization/2. Otomatik Yerleştir (Sahne + Prefab UI & 3D Text)")]
    public static void AutoAttachComponentsToSceneAndPrefabs()
    {
        if (!File.Exists(EnglishJsonPath))
        {
            Debug.LogError("[Localization] Önce '1. Tüm 6 Dil Dosyasını Oluştur' menüsünü çalıştırın!");
            return;
        }

        var file = JsonUtility.FromJson<LocalizationManager.LocalizationFile>(File.ReadAllText(EnglishJsonPath, Encoding.UTF8));
        if (file?.entries == null) return;

        var valueToKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in file.entries)
        {
            if (e != null && !string.IsNullOrEmpty(e.key) && !string.IsNullOrEmpty(e.value))
            {
                string norm = e.value.Trim();
                if (!valueToKey.ContainsKey(norm))
                    valueToKey[norm] = e.key;
            }
        }

        int attachedScene = 0;
        int attachedPrefabs = 0;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            foreach (GameObject root in activeScene.GetRootGameObjects())
            {
                TMP_Text[] allTexts = root.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text tmp in allTexts)
                {
                    if (tmp == null || string.IsNullOrWhiteSpace(tmp.text)) continue;
                    string normText = tmp.text.Trim();
                    if (!valueToKey.TryGetValue(normText, out string key)) continue;

                    LocalizedTMPText locComp = tmp.GetComponent<LocalizedTMPText>();
                    if (locComp == null) locComp = Undo.AddComponent<LocalizedTMPText>(tmp.gameObject);
                    if (locComp == null) continue;

                    SerializedObject so = new SerializedObject(locComp);
                    so.FindProperty("localizationKey").stringValue = key;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tmp.gameObject);
                    attachedScene++;
                }
            }
            EditorSceneManager.MarkSceneDirty(activeScene);
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/TextMesh Pro/")) continue;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            if (prefabRoot == null) continue;

            bool modified = false;
            TMP_Text[] allTexts = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text tmp in allTexts)
            {
                if (tmp == null || string.IsNullOrWhiteSpace(tmp.text)) continue;
                string normText = tmp.text.Trim();
                if (!valueToKey.TryGetValue(normText, out string key)) continue;

                LocalizedTMPText locComp = tmp.GetComponent<LocalizedTMPText>();
                if (locComp == null) locComp = tmp.gameObject.AddComponent<LocalizedTMPText>();
                if (locComp == null) continue;

                SerializedObject so = new SerializedObject(locComp);
                so.FindProperty("localizationKey").stringValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
                modified = true;
                attachedPrefabs++;
            }

            if (modified)
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"<color=cyan><b>[LOCALIZATION AUTO-BIND]</b></color> Sahne objeleri: <b>{attachedScene}</b>, Prefab objeleri: <b>{attachedPrefabs}</b> otomatik bağlandı!");
    }
}
#endif