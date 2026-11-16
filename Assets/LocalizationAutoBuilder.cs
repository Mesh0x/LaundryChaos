#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class LocalizationAutoBuilder
{
    private const string OutputFolder = "Assets/Resources/Localization";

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
        new("ui_text_tmp_4", "New Laundry", "Yeni Çamaşır", "Nueva Ropa", "Новая одежда", "新しい洗濯物", "新衣物"),
        new("ui_text_tmp_5", "Random", "Rastgele", "Aleatorio", "Случайно", "ランダム", "随机"),
        new("ui_rewardtext", "+999", "+999", "+999", "+999", "+999", "+999"),
        new("world3d_text_tmp_1", "0/20", "0/20", "0/20", "0/20", "0/20", "0/20"),

        // --- KARAKTERLER & ODALAR ---
        new("so_charactertypedata_aircraft_charactername", "AirCraft", "Uçak", "Avión", "Самолёт", "航空機", "飞机"),
        new("so_charactertypedata_baby_charactername", "Baby", "Bebek", "Bebé", "Малыш", "赤ちゃん", "宝宝"),
        new("so_transfermachineprofile_dryingroom_profilename", "Drying Room Chute", "Kurutma Odası Kanalı", "Conducto de Secado", "Желоб сушильной", "乾燥室シュート", "烘干室滑道"),
        new("so_charactertypedata_girl_charactername", "Worker Bot", "İşçi Bot", "Bot Trabajador", "Рабочий бот", "ワーカーボット", "工作机器人"),
        new("so_transfermachineprofile_ironroom_profilename", "Iron Room", "Ütü Odası", "Sala de Planchado", "Гладильная комната", "アイロン室", "熨烫室"),
        new("so_charactertypedata_laundrythrowermachinedata_charactername", "Dirty Laundry Fabricator", "Kirli Çamaşır Üretici", "Fabricador de Ropa Sucia", "Генератор грязного белья", "汚れ物製造機", "脏衣制造机"),
        new("so_charactertypedata_oldman_charactername", "Old Man", "Yaşlı Adam", "Anciano", "Старик", "老人", "老人"),
        new("so_transfermachineprofile_washingroom_profilename", "Washing Room Chute", "Yıkama Odası Kanalı", "Conducto de Lavado", "Желоб прачечной", "洗濯室シュート", "洗衣室滑道"),

        // --- ÇAMAŞIR İSİMLERİ ---
        new("so_laundrydata_babydiaper_laundryname", "Baby Diaper", "Bebek Bezi", "Pañal de Bebé", "Подгузник", "おむつ", "婴儿尿布"),
        new("so_laundrydata_bikinibottom_laundryname", "Bikini Bottom", "Bikini Altı", "Braguita de Bikini", "Плавки бикини", "ビキニボトム", "比基尼下装"),
        new("so_laundrydata_bikinitop_laundryname", "Bikini Top", "Bikini Üstü", "Top de Bikini", "Лиф бикини", "ビキニトップ", "比基尼上装"),
        new("so_laundrydata_hatdata_laundryname", "Hat", "Şapka", "Sombrero", "Шляпа", "帽子", "帽子"),
        new("so_laundrydata_pant_laundryname", "Pants", "Pantolon", "Pantalones", "Брюки", "ズボン", "裤子"),
        new("so_laundrydata_parachute_laundryname", "Parachute", "Paraşüt", "Paracaídas", "Парашют", "パラシュート", "降落伞"),
        new("so_laundrydata_pillowdata_laundryname", "Pillow", "Yastık", "Almohada", "Подушка", "枕", "枕头"),
        new("so_laundrydata_pinkbriefs_laundryname", "Briefs", "İç Çamaşırı", "Ropa Interior", "Нижнее бельё", "ブリーフ", "内裤"),
        new("so_laundrydata_shortdata_laundryname", "Shorts", "Şort", "Pantalones Cortos", "Шорты", "ショートパンツ", "短裤"),
        new("so_laundrydata_skirtgirl_laundryname", "Skirt", "Etek", "Falda", "Юбка", "スカート", "裙子"),
        new("so_laundrydata_socksprefab_laundryname", "Socks", "Çorap", "Calcetines", "Носки", "靴下", "袜子"),
        new("so_laundrydata_tigerskine_laundryname", "Tiger Skin", "Kaplan Postu", "Piel de Tigre", "Шкура тигра", "トラの毛皮", "虎皮"),
        new("so_laundrydata_tshirt_laundryname", "T-Shirt", "Tişört", "Camiseta", "Футболка", "Tシャツ", "T恤"),

        // --- GÖREVLER (QUESTS) ---
        new("so_questdata_dyn_01_wash50_questtitle", "Collect 50 Dirty Laundries", "50 Kirli Çamaşır Topla", "Recoge 50 Prendas Sucias", "Соберите 50 грязных вещей", "汚れ物を50個集める", "收集50件脏衣服"),
        new("so_questdata_dyn_02_cash2500_questtitle", "Earn $2,500 Cash", "$2,500 Para Kazan", "Gana $2,500 en Efectivo", "Заработайте $2,500", "$2,500を稼ぐ", "赚取 $2,500 现金"),
        new("so_questdata_dyn_03_hire2workers_questtitle", "Hire 2 Staff Members", "2 Çalışan İşe Al", "Contrata 2 Empleados", "Наймите 2 работников", "スタッフを2人雇う", "雇佣2名员工"),
        new("so_questdata_dyn_04_buymachine_questtitle", "Purchase 1 Machine", "1 Makine Satın Al", "Compra 1 Máquina", "Купите 1 машину", "洗濯機を1台購入する", "购买1台洗衣机"),
        new("so_questdata_dyn_05_unlockroom_questtitle", "Unlock Another Room", "Yeni Bir Oda Aç", "Desbloquea Otra Sala", "Откройте новую комнату", "別の部屋を解放する", "解锁新房间"),
        new("so_questdata_dyn_06_dry30laundries_questtitle", "Dry 30 Wet Laundries", "30 Islak Çamaşır Kurut", "Seca 30 Prendas Mojadas", "Высушите 30 мокрых вещей", "濡れた洗濯物を30個乾かす", "烘干30件湿衣服"),
        new("so_questdata_dyn_07_deliver25clean_questtitle", "Deliver 25 Clean Laundries", "25 Temiz Çamaşır Teslim Et", "Entrega 25 Prendas Limpias", "Доставьте 25 чистых вещей", "きれいな洗濯物を25個届ける", "交付25件干净衣服"),
        new("so_questdata_dyn_08_iron20laundries_questtitle", "Iron 20 Laundries", "20 Çamaşır Ütüle", "Plancha 20 Prendas", "Погладьте 20 вещей", "洗濯物を20個アイロンがけする", "熨烫20件衣服"),
        new("so_questdata_dyn_09_pack15boxes_questtitle", "Pack 15 Laundry Boxes", "15 Çamaşır Kutusu Paketle", "Empaca 15 Cajas de Ropa", "Упакуйте 15 коробок белья", "洗濯ボックスを15箱梱包する", "打包15箱衣物"),
        new("so_questdata_dyn_10_send5trucks_questtitle", "Dispatch 5 Cargo Trucks", "5 Kargo TIR'ı Gönder", "Envía 5 Camiones de Carga", "Отправьте 5 грузовиков", "貨物トラックを5台出荷する", "派出5辆货车"),
        new("so_questdata_end_01_iron_questtitle", "Buy an Iron", "Bir Ütü Satın Al", "Compra una Plancha", "Купите утюг", "アイロンを購入する", "购买一台熨斗"),
        new("so_questdata_end_01_ironroom_questtitle", "Unlock Ironing Room", "Ütü Odasını Aç", "Desbloquea la Sala de Planchado", "Откройте гладильную комнату", "アイロン室を解放する", "解锁熨烫室"),
        new("so_questdata_end_02_iron1_questtitle", "Iron 1 Laundry", "1 Çamaşır Ütüle", "Plancha 1 Prenda", "Погладьте 1 вещь", "洗濯物を1個アイロンがけする", "熨烫1件衣服"),
        new("so_questdata_end_03_autoironskill_questtitle", "Unlock Auto Ironing Skill", "Otomatik Ütü Yeteneğini Aç", "Desbloquea Planchado Automático", "Откройте навык автоглажки", "自動アイロンスキルを解放する", "解锁自动熨烫技能"),
        new("so_questdata_end_04_iron100_questtitle", "Iron 100 Laundries", "100 Çamaşır Ütüle", "Plancha 100 Prendas", "Погладьте 100 вещей", "洗濯物を100個アイロンがけする", "熨烫100件衣服"),
        new("so_questdata_end_04_packmachine_questtitle", "Buy Packaging Machine", "Paketleme Makinesi Al", "Compra Máquina Empacadora", "Купите упаковочную машину", "梱包機を購入する", "购买打包机"),
        new("so_questdata_end_05_deliver10_questtitle", "Deliver 10 Packages", "10 Paket Teslim Et", "Entrega 10 Paquetes", "Доставьте 10 посылок", "荷物を10個配達する", "交付10个包裹"),
        new("so_questdata_end_06_pack1_questtitle", "Pack 1 Box", "1 Kutu Paketle", "Empaca 1 Caja", "Упакуйте 1 коробку", "箱を1つ梱包する", "打包1个箱子"),
        new("so_questdata_end_06_skillmax_questtitle", "Unlock 50 Skills in Total", "Toplam 50 Yetenek Aç", "Desbloquea 50 Habilidades", "Откройте 50 навыков всего", "スキルを合計50個解放する", "总共解锁50个技能"),
        new("so_questdata_end_07_deliver1_questtitle", "Deliver 1 Package by Truck", "TIR ile 1 Paket Teslim Et", "Entrega 1 Paquete en Camión", "Доставьте 1 посылку грузовиком", "トラックで荷物を1個配達する", "用货车交付1个包裹"),
        new("so_questdata_end_09_deliver100_questtitle", "Deliver 100 Packages", "100 Paket Teslim Et", "Entrega 100 Paquetes", "Доставьте 100 посылок", "荷物を100個配達する", "交付100个包裹"),
        new("so_questdata_end_10_deliver500_questtitle", "Deliver 500 Packages", "500 Paket Teslim Et", "Entrega 500 Paquetes", "Доставьте 500 посылок", "荷物を500個配達する", "交付500个包裹"),
        new("so_questdata_end_11_deliver1000_questtitle", "Deliver 1,000 Packages", "1,000 Paket Teslim Et", "Entrega 1,000 Paquetes", "Доставьте 1,000 посылок", "荷物を1,000個配達する", "交付1,000个包裹"),
        new("so_questdata_end_12_skillmax_questtitle", "Unlock & Max All Skills", "Tüm Yetenekleri Aç ve Maksla", "Desbloquea y Maximiza Todo", "Откройте и улучшите все навыки", "全スキルを解放・最大強化する", "解锁并升满所有技能"),
        new("so_questdata_inf_01_collect_questtitle", "Collect Dirty Laundries", "Kirli Çamaşır Topla", "Recoge Ropa Sucia", "Собирайте грязное бельё", "汚れ物を集める", "收集脏衣服"),
        new("so_questdata_inf_01_wash_questtitle", "Wash Laundries", "Çamaşır Yıka", "Lava Ropa", "Стирайте бельё", "洗濯物を洗う", "清洗衣物"),
        new("so_questdata_inf_02_earn_questtitle", "Earn Cash", "Para Kazan", "Gana Dinero", "Зарабатывайте деньги", "お金を稼ぐ", "赚取现金"),
        new("so_questdata_inf_03_deliver_questtitle", "Deliver Packages", "Paket Teslim Et", "Entrega Paquetes", "Доставляйте посылки", "荷物を配達する", "交付包裹"),
        new("so_questdata_intro_01_worker15_questtitle", "Hire 15 Workers", "15 İşçi İşe Al", "Contrata 15 Trabajadores", "Наймите 15 работников", "作業員を15人雇う", "雇佣15名工人"),
        new("so_questdata_intro_02_buybot_questtitle", "Buy an Auto-Collector Bot", "Otomatik Toplayıcı Bot Al", "Compra un Bot Recolector", "Купите бота-сборщика", "自動回収ボットを購入する", "购买自动收集机器人"),
        new("so_questdata_intro_03_hiregirl_questtitle", "Hire 1 Girl Worker", "1 Kadın Çalışan İşe Al", "Contrata 1 Trabajadora", "Наймите 1 работницу", "女性スタッフを1人雇う", "雇佣1名女工"),
        new("so_questdata_intro_03_skill7_questtitle", "Unlock 7 Skills in Total", "Toplam 7 Yetenek Aç", "Desbloquea 7 Habilidades", "Откройте 7 навыков всего", "スキルを合計7個解放する", "总共解锁7个技能"),
        new("so_questdata_intro_04_hirebaby_questtitle", "Hire 1 Baby Worker", "1 Bebek Çalışan Al", "Contrata 1 Bebé Trabajador", "Наймите 1 малыша", "赤ちゃんスタッフを1人雇う", "雇佣1名宝宝工人"),
        new("so_questdata_intro_05_hiretiger_questtitle", "Hire 1 Tiger", "1 Kaplan İşe Al", "Contrata 1 Tigre", "Наймите 1 тигра", "トラを1頭雇う", "雇佣1只老虎"),
        new("so_questdata_intro_06_skill1_questtitle", "Upgrade 1 Skill in Skill Tree", "Yetenek Ağacında 1 Yetenek Geliştir", "Mejora 1 Habilidad en el Árbol", "Улучшите 1 навык в древе", "スキルツリーで1つ強化する", "在技能树中升级1个技能"),
        new("so_questdata_intro_08_spendcash500_questtitle", "Spend $500 Cash", "$500 Para Harca", "Gasta $500 en Efectivo", "Потратьте $500", "$500を使う", "花费 $500 现金"),
        new("so_questdata_intro_09_spenddet20_questtitle", "Spend 20 Detergent", "20 Deterjan Harca", "Gasta 20 de Detergente", "Потратьте 20 порошка", "洗剤を20個使う", "消耗20份洗衣液"),
        new("so_questdata_mid_01_secondmachine_questtitle", "Unlock Second Machine Slot", "İkinci Makine Yuvasını Aç", "Desbloquea Segunda Ranura", "Откройте 2-й слот машины", "2台目の洗濯機枠を解放する", "解锁第二个洗衣机槽位"),
        new("so_questdata_mid_02_buymachine_questtitle", "Purchase a New Machine", "Yeni Bir Makine Satın Al", "Compra una Máquina Nueva", "Купите новую машину", "新しい洗濯機を購入する", "购买一台新洗衣机"),
        new("so_questdata_mid_03_buythrower_questtitle", "Buy a Laundry Thrower", "Çamaşır Fırlatıcı Al", "Compra Lanzador de Ropa", "Купите метатель белья", "洗濯物ランチャーを購入する", "购买抛衣机"),
        new("so_questdata_mid_03_dryerroom_questtitle", "Unlock Dryer Room", "Kurutma Odasını Aç", "Desbloquea Sala de Secado", "Откройте сушильную комнату", "乾燥室を解放する", "解锁烘干室"),
        new("so_questdata_mid_04_transfermachine_questtitle", "Buy a Transfer Machine", "Transfer Makinesi Al", "Compra Máquina de Transferencia", "Купите передаточную машину", "転送機を購入する", "购买传输机"),
        new("so_questdata_mid_04_worker40_questtitle", "Reach 40 Workers", "40 İşçiye Ulaş", "Alcanza 40 Trabajadores", "Достигните 40 работников", "作業員40人に到達する", "达到40名工人"),
        new("so_questdata_mid_05_catapult_questtitle", "Buy a Catapult", "Mancınık Satın Al", "Compra una Catapulta", "Купите катапульту", "カタパルトを購入する", "购买弹射器"),
        new("so_questdata_mid_06_fan_questtitle", "Buy a Fan", "Vantilatör Satın Al", "Compra un Ventilador", "Купите вентилятор", "送風機を購入する", "购买风扇"),
        new("so_questdata_mid_07_skill25_questtitle", "Unlock 25 Skills in Total", "Toplam 25 Yetenek Aç", "Desbloquea 25 Habilidades", "Откройте 25 навыков всего", "スキルを合計25個解放する", "总共解锁25个技能"),
        new("so_questdata_mid_09_startcombi_questtitle", "Turn On the Combi Boiler Once", "Kombiyi 1 Kez Çalıştır", "Enciende la Caldera Una Vez", "Включите бойлер 1 раз", "ボイラーを1回起動する", "开启一次燃气锅炉"),
        new("so_questdata_mid_10_buyaircraft_questtitle", "Buy 1 Aircraft", "1 Uçak Satın Al", "Compra 1 Avión", "Купите 1 самолёт", "航空機を1機購入する", "购买1架飞机"),
        new("so_questdata_mid_12_skill40_questtitle", "Unlock 40 Skills in Total", "Toplam 40 Yetenek Aç", "Desbloquea 40 Habilidades", "Откройте 40 навыков всего", "スキルを合計40個解放する", "总共解锁40个技能"),
        new("so_questdata_mid_13_spendcash5000_questtitle", "Spend $5,000 Cash", "$5,000 Para Harca", "Gasta $5,000 en Efectivo", "Потратьте $5,000", "$5,000を使う", "花费 $5,000 现金"),
        new("so_questdata_mid_14_spenddet150_questtitle", "Spend 150 Detergent", "150 Deterjan Harca", "Gasta 150 de Detergente", "Потратьте 150 порошка", "洗剤を150個使う", "消耗150份洗衣液"),
        new("so_questdata_tut_01_collect_questtitle", "Collect 10 Dirty Laundries", "10 Kirli Çamaşır Topla", "Recoge 10 Prendas Sucias", "Соберите 10 грязных вещей", "汚れ物を10個集める", "收集10件脏衣服"),
        new("so_questdata_tut_02_earncash_questtitle", "Earn $150 Cash", "$150 Para Kazan", "Gana $150 en Efectivo", "Заработайте $150", "$150を稼ぐ", "赚取 $150 现金"),
        new("so_questdata_tut_02_wash_questtitle", "Wash 5 Laundries", "5 Çamaşır Yıka", "Lava 5 Prendas", "Постирайте 5 вещей", "洗濯物を5個洗う", "清洗5件衣服"),
        new("so_questdata_tut_03_hire_questtitle", "Hire 1 Worker", "1 İşçi İşe Al", "Contrata 1 Trabajador", "Наймите 1 работника", "作業員を1人雇う", "雇佣1名工人"),
        new("so_questdata_tut_04_basket_questtitle", "Upgrade Basket Capacity", "Sepet Kapasitesini Yükselt", "Mejora Capacidad de Cesta", "Улучшите вместимость корзины", "カゴの容量をアップグレード", "升级洗衣篮容量"),
        new("so_questdata_tut_04_buymachine_questtitle", "Buy a Washing Machine", "Çamaşır Makinesi Satın Al", "Compra una Lavadora", "Купите стиральную машину", "洗濯機を購入する", "购买一台洗衣机"),
        new("so_questdata_tut_05_cleanfloor_questtitle", "Clean 3 Puddles", "3 Su Birikintisi Temizle", "Limpia 3 Charcos", "Уберите 3 лужи", "水たまりを3つ掃除する", "清理3处水渍"),
        new("so_questdata_tut_05_unlockfirstroom_questtitle", "Unlock a New Room", "Yeni Bir Oda Aç", "Desbloquea una Sala Nueva", "Откройте новую комнату", "新しい部屋を解放する", "解锁一个新房间"),
        new("so_questdata_tut_06_repair_questtitle", "Repair 1 Broken Machine", "1 Bozuk Makine Tamir Et", "Repara 1 Máquina Rota", "Почините 1 сломанную машину", "壊れた洗濯機を1台修理する", "修理1台损坏的洗衣机"),
        new("so_questdata_tut_07_tree_questtitle", "Open Skill Tree", "Yetenek Ağacını Aç", "Abre el Árbol de Habilidades", "Откройте древо навыков", "スキルツリーを開く", "打开技能树"),
        new("so_questdata_tut_08_skilldirect_questtitle", "Unlock Direct to Machine Skill", "Doğrudan Makineye Yeteneğini Aç", "Desbloquea Envío Directo", "Откройте навык прямого заброса", "洗濯機直送スキルを解放する", "解锁直送洗衣机技能"),
        new("so_questdata_tut_09_skillauto_questtitle", "Unlock Auto Wash Skill", "Otomatik Yıkama Yeteneğini Aç", "Desbloquea Lavado Automático", "Откройте навык автостирки", "自動洗濯スキルを解放する", "解锁自动洗涤技能"),

        // --- SKILL İSİM VE AÇIKLAMALARI ---
        new("so_skilldata_aircraft_skillname", "Parachute Supply Crate", "Paraşütlü İkmal Sandığı", "Caja de Suministros", "Парашютный ящик", "パラシュート補給箱", "降落伞补给箱"),
        new("so_skilldata_aircraft_description", "Increases the chance of dropping a rare parachute supply crate packed with massive laundry bundles!", "Devasa çamaşır yığınlarıyla dolu nadir paraşüt sandığı düşme şansını artırır!", "¡Aumenta la probabilidad de lanzar una caja en paracaídas llena de montones de ropa!", "Увеличивает шанс сброса редкого парашютного ящика с огромной кучей белья!", "大量の洗濯物が詰まったレアな補給箱が投下される確率が上昇します！", "提高空投装满大量衣物的稀有降落伞补给箱的概率！"),
        new("so_skilldata_aircraftoilschance_skillname", "Engine Oil Leak", "Motor Yağı Sızıntısı", "Fuga de Aceite de Motor", "Утечка моторного масла", "エンジンオイル漏れ", "引擎机油泄漏"),
        new("so_skilldata_aircraftoilschance_description", "Causes the aircraft's worn turbines to drip thick black motor oil, intensely staining laundry for massive detergent rewards!", "Uçağın aşınmış türbinlerinden koyu siyah motor yağı damlamasını sağlar; çamaşırları yoğun kirleterek dev deterjan ödülleri kazandırır!", "¡Hace que las turbinas goteen aceite negro espeso, manchando la ropa para obtener enormes recompensas de detergente!", "Турбины самолёта капают густым чёрным маслом, сильно пачкая бельё ради огромных наград порошка!", "航空機のタービンから黒いオイルが滴り、洗濯物を強く汚して大量の洗剤報酬を生み出します！", "使飞机老化的涡轮滴落浓黑机油，重度弄脏衣物以换取巨额洗衣液奖励！"),
        new("so_skilldata_aircraftthrowspeed_skillname", "Twin-Turboprop Boost", "Çift Turboprop Gücü", "Impulso Biturbohélice", "Двойной турбовинтовой форсаж", "ツインターボプロップ加速", "双涡桨引擎加速"),
        new("so_skilldata_aircraftthrowspeed_description", "Supercharges the aircraft's engines and flight frequency, dropping laundry across the facility much faster.", "Uçağın motorlarını ve uçuş sıklığını güçlendirerek tesise çok daha hızlı çamaşır bırakmasını sağlar.", "Potencia los motores y la frecuencia de vuelo del avión, soltando ropa mucho más rápido.", "Усиливает двигатели и частоту полётов самолёта, ускоряя сброс белья по всей фабрике.", "航空機のエンジンと飛行頻度を強化し、施設全体へより速く洗濯物を投下します。", "强化飞机引擎和飞行频率，更快地向工厂投放衣物。"),
        new("so_skilldata_autogarage_skillname", "Automatic Garage Door Sensor", "Otomatik Garaj Kapısı Sensörü", "Sensor Automático de Garaje", "Автодатчик ворот гаража", "自動ガレージドアセンサー", "自动车库门传感器"),
        new("so_skilldata_autogarage_description", "Installs an automated scanner on your exterior garage door so the truck never has to wait for you to open it!", "Dış garaj kapısına otomatik tarayıcı kurar; böylece kargo TIR'ı kapıyı açmanı beklemeden içeri girer!", "¡Instala un escáner automático en la puerta del garaje para que el camión nunca tenga que esperar!", "Устанавливает автосканер на ворота гаража, чтобы грузовику не приходилось ждать открытия!", "ガレージドアに自動スキャナーを設置し、トラックがドアの開閉を待つ必要がなくなります！", "在车库外门安装自动扫描仪，货车无需等待手动开门！"),
        new("so_skilldata_autowash_skillname", "Smart Auto-Starter", "Akıllı Otomatik Başlatıcı", "Autoarranque Inteligente", "Умный автозапуск", "スマート自動スタート", "智能自动启动器"),
        new("so_skilldata_autowash_description", "Automatically starts the washing cycle as soon as a machine is full.", "Makine dolduğu anda yıkama döngüsünü otomatik olarak başlatır.", "Inicia automáticamente el ciclo de lavado en cuanto la máquina se llena.", "Автоматически запускает цикл стирки, как только машина заполняется.", "洗濯機がいっぱいになるとすぐに自動で洗濯サイクルを開始します。", "洗衣机装满后立即自动开始洗涤循环。"),
        new("so_skilldata_babythrowerspeed_skillname", "Toddler Tantrum Throw", "Yaramaz Bebek Atışı", "Lanzamiento Rabioso de Bebé", "Детский бросок", "やんちゃ投げ", "淘气宝宝速投"),
        new("so_skilldata_babythrowerspeed_description", "Makes babies toss dirty clothes and diapers at an energetic, chaotic speed.", "Bebeklerin kirli kıyafet ve bezleri enerjik, kaotik bir hızla fırlatmasını sağlar.", "Hace que los bebés lancen ropa sucia y pañales a una velocidad caótica y energética.", "Заставляет малышей швырять грязную одежду и подгузники с бешеной скоростью.", "赤ちゃんが汚れた服やおむつを元気いっぱいの猛スピードで投げ飛ばします。", "让宝宝以充满活力的狂热速度抛扔脏衣服和尿布。"),
        new("so_skilldata_briefincomemultiplier_skillname", "Silk Underwear Wash", "İpek İç Çamaşırı Yıkama", "Lavado de Ropa Interior de Seda", "Стирка шёлкового белья", "シルク下着クリーニング", "真丝内衣精洗"),
        new("so_skilldata_briefincomemultiplier_description", "Massively increases the cash value of washed Underwear.", "Yıkanan iç çamaşırlarının nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de la ropa interior lavada.", "Значительно увеличивает денежную стоимость выстиранного нижнего белья.", "洗濯した下着の売却価格を大幅に引き上げます。", "大幅提升洗净内衣的现金价值。"),
        new("so_skilldata_catapultspeed_skillname", "Hydraulic Catapult Overclock", "Hidrolik Mancınık Hız Aşırtma", "Sobrecarga Hidráulica de Catapulta", "Гидравлический разгон катапульты", "油圧カタパルト強化", "液压弹射器超频"),
        new("so_skilldata_catapultspeed_description", "Upgrades catapult hydraulic winches, reducing launch delays and speeding up projectile flight times.", "Mancınık hidrolik vinçlerini geliştirerek fırlatma gecikmelerini azaltır ve uçuş süresini hızlandırır.", "Mejora los cabrestantes hidráulicos, reduciendo retrasos y acelerando el vuelo.", "Улучшает гидравлику катапульт, сокращая задержки запуска и ускоряя полёт белья.", "カタパルトの油圧ウインチを強化し、発射遅延を減らして飛行速度を高めます。", "升级弹射器液压绞盘，减少发射延迟并加快抛射飞行速度。"),
        new("so_skilldata_crowpoopcount_skillname", "Crow Flock", "Karga Sürüsü", "Bandada de Cuervos", "Стая ворон", "カラスの群れ", "乌鸦群"),
        new("so_skilldata_crowpoopcount_description", "Attracts crows to circle over the laundromat. Each level summons another crow!", "Çamaşırhanenin üzerinde dönen kargaları çeker. Her seviye yeni bir karga çağırır!", "Atrae cuervos sobre la lavandería. ¡Cada nivel invoca un cuervo más!", "Привлекает ворон кружить над прачечной. Каждый уровень призывает ещё одну ворону!", "コインランドリーの上空にカラスを呼び寄せます。レベルごとにカラスが1羽増えます！", "吸引乌鸦在洗衣店上空盘旋。每升一级额外召唤一只乌鸦！"),
        new("so_skilldata_crowpooppotency_skillname", "Toxic Splat", "Zehirli Leke", "Salpicadura Tóxica", "Токсичный шлепок", "猛毒スプラット", "剧毒污渍"),
        new("so_skilldata_crowpooppotency_description", "Greatly increases the dirtiness amount applied to laundry hit by crows.", "Kargaların isabet ettirdiği çamaşırlara eklenen kirlilik miktarını büyük ölçüde artırır.", "Aumenta enormemente la suciedad aplicada a la ropa alcanzada por los cuervos.", "Значительно увеличивает загрязнение белья, в которое попали вороны.", "カラスのフンが当たった洗濯物に付与される汚れ量を大幅に増加させます。", "大幅增加被乌鸦击中衣物的脏污值。"),
        new("so_skilldata_crowspeed_skillname", "Aggressive Digestion", "Hızlı Sindirim", "Digestión Agresiva", "Быстрое пищеварение", "高速消化", "急速消化"),
        new("so_skilldata_crowspeed_description", "Makes the crow poop much more frequently across the laundromat floor.", "Kargaların çamaşırhane zeminine çok daha sık dışkı bırakmasını sağlar.", "Hace que los cuervos ensucien el suelo de la lavandería con mucha más frecuencia.", "Заставляет ворон гадить на пол прачечной гораздо чаще.", "カラスがランドリーの床にフンを落とす頻度が大幅に上がります。", "使乌鸦更频繁地在洗衣店地板上排泄污物。"),
        new("so_skilldata_directtomachine_skillname", "Direct Chute System", "Doğrudan Makine Kanalı", "Sistema de Conducto Directo", "Система прямой подачи", "ダイレクトシュートシステム", "直达洗衣机滑道"),
        new("so_skilldata_directtomachine_description", "Collected laundry flies straight into available washing machines, bypassing the basket.", "Toplanan çamaşırlar sepeti atlayarak doğrudan müsait çamaşır makinelerine uçar.", "La ropa recogida vuela directo a las lavadoras disponibles sin pasar por la cesta.", "Собранное бельё летит прямо в свободные стиральные машины, минуя корзину.", "回収した洗濯物がカゴを通らず、空いている洗濯機へ直接飛び込みます。", "收集的衣物绕过洗衣篮，直接飞入可用的洗衣机。"),
        new("so_skilldata_fanfly_skillname", "Gale Force Auto-Chute", "Fırtına Gücü Otomatik Sevkiyat", "Auto-Conducto Vendaval", "Ураганный автосброс", "暴風オートシュート", "狂风自动滑道"),
        new("so_skilldata_fanfly_description", "Harnesses gale-force gusts from the fans. The instant clothes finish drying, the wind automatically propels them straight into the target collection zone!", "Vantilatörlerin fırtına gücündeki rüzgarını kullanır. Kıyafetler kuruduğu an rüzgar onları doğrudan toplama bölgesine uçurur!", "¡Aprovecha ráfagas huracanadas! En cuanto la ropa se seca, el viento la impulsa directo a la zona de entrega.", "Использует ураганные порывы вентиляторов: высохшая одежда мгновенно улетает в зону сбора!", "送風機の暴風を利用し、乾いた瞬間の衣類を自動的に回収ゾーンへ吹き飛ばします！", "利用风扇的狂风气流，衣物一烘干便自动吹入目标收集区！"),
        new("so_skilldata_fanskill_skillname", "Industrial Fan Motor", "Endüstriyel Fan Motoru", "Motor de Ventilador Industrial", "Промышленный мотор вентилятора", "産業用ファンモーター", "工业风扇电机"),
        new("so_skilldata_fanskill_description", "Upgrades the drying fan motors. Drastically increases fan rotation speed and how fast wet laundry gets dried.", "Kurutma fanı motorlarını geliştirir. Pervane dönüş hızını ve ıslak çamaşırların kuruma süresini ciddi oranda hızlandırır.", "Mejora los motores de secado, aumentando drásticamente la velocidad de giro y el secado.", "Улучшает моторы сушильных вентиляторов, резко ускоряя вращение и сушку белья.", "乾燥ファンのモーターを強化し、回転速度と濡れた洗濯物の乾燥スピードを劇的に高めます。", "升级烘干风扇电机，大幅提高风扇转速和湿衣烘干速度。"),
        new("so_skilldata_girlthrowspeed_skillname", "Rapid Girl Precision", "Seri Çalışan İsabeti", "Precisión Rápida", "Молниеносная точность", "高速ガール投擲", "疾速女工投掷"),
        new("so_skilldata_girlthrowspeed_description", "Boosts helper girl throwing speed, tossing fashionable clothes rapidly across the floor.", "Yardımcı kızın atış hızını artırarak şık kıyafetleri zemine çok daha hızlı fırlatmasını sağlar.", "Aumenta la velocidad de lanzamiento de la ayudante, arrojando ropa de moda rápidamente.", "Повышает скорость бросков помощницы, позволяя ей быстро раскидывать модную одежду.", "アシスタントガールの投擲速度を上げ、おしゃれな服を素早く床へ投げ出します。", "提升助手女工的抛扔速度，快速将时尚衣物投向地面。"),
        new("so_skilldata_grounddecay_skillname", "Stain Shield Coating", "Leke Kalkanı Kaplaması", "Recubrimiento Escudo", "Защитное покрытие", "ステインシールド加工", "防消散保护涂层"),
        new("so_skilldata_grounddecay_description", "Prevents clothes on the floor from decaying and disappearing for a much longer time.", "Yerdeki kıyafetlerin çok daha uzun süre bozulup kaybolmasını önler.", "Evita que la ropa en el suelo se deteriore y desaparezca durante mucho más tiempo.", "Не даёт одежде на полу портиться и исчезать гораздо дольше.", "床に落ちた服が劣化して消えるまでの時間を大幅に延ばします。", "防止地上的衣物过快消散，大幅延长留存时间。"),
        new("so_skilldata_gumfrequency_skillname", "Chain Chewer", "Seri Sakız Çiğneyici", "Masticador en Cadena", "Неутомимый жеватель", "連続ガム噛み", "连环嚼泡泡糖"),
        new("so_skilldata_gumfrequency_description", "Kids chew and blow sticky bubblegum much faster, throwing them at a rapid pace.", "Çocuklar yapışkan sakızları çok daha hızlı çiğneyip şişirir ve seri şekilde fırlatır.", "Los niños mastican y lanzan chicles pegajosos mucho más rápido.", "Дети жуют и выплёвывают липкую жвачку гораздо быстрее.", "子供たちが粘着ガムを素早く噛んで膨らませ、ハイペースで投げつけます。", "孩子们更快地嚼吹粘性泡泡糖，高频率地四处乱扔。"),
        new("so_skilldata_gumpotency_skillname", "Mega Splat Bubble", "Dev Yapışkan Balon", "Mega Burbuja Pegajosa", "Мега-пузырь жвачки", "メガスプラットバブル", "巨型粘粘泡泡"),
        new("so_skilldata_gumpotency_description", "Makes bubblegum larger and extra sticky, heavily increasing dirtiness applied on splash.", "Sakızları daha büyük ve ekstra yapışkan hale getirerek sıçradığında verdiği kirliliği artırır.", "Hace los chicles más grandes y pegajosos, aumentando mucho la suciedad al impactar.", "Делает жвачку больше и липче, сильно повышая загрязнение при попадании.", "ガムをより大きく超粘着にし、付着時の汚れ量を大幅に増加させます。", "让泡泡糖变得更大更粘，溅落时大幅增加脏污值。"),
        new("so_skilldata_gumthrower_skillname", "Troublemaker Squad", "Yaramaz Çocuk Ekibi", "Escuadrón Travieso", "Банда хулиганов", "いたずらっ子軍団", "捣蛋鬼小队"),
        new("so_skilldata_gumthrower_description", "Hires street kids to hang around and spit sticky gum across the shop floor. More kids per level!", "Dükkan zeminine yapışkan sakız atmaları için sokak çocukları tutar. Her seviyede daha fazla çocuk!", "Contrata niños traviesos para lanzar chicles pegajosos por el suelo. ¡Más niños por nivel!", "Нанимает уличных ребят разбрасывать липкую жвачку по полу. Больше детей с каждым уровнем!", "店内の床に粘着ガムを吐き散らす悪ガキを雇います。レベルごとに人数増加！", "雇佣街头小孩在店里到处吐粘性泡泡糖。每升一级增加人数！"),
        new("so_skilldata_hatmultiplier_skillname", "Crown Hat Restoration", "Kraliyet Şapkası Restorasyonu", "Restauración de Sombreros", "Реставрация королевских шляп", "王冠ハット修復", "皇冠礼帽翻新"),
        new("so_skilldata_hatmultiplier_description", "Massively increases the cash value of washed Hats.", "Yıkanan şapkaların nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de los sombreros lavados.", "Значительно увеличивает денежную стоимость выстиранных шляп.", "洗濯した帽子の売却価格を大幅に引き上げます。", "大幅提升洗净帽子的现金价值。"),
        new("so_skilldata_incomemultiplier_skillname", "Golden Detergent", "Altın Deterjan", "Detergente Dorado", "Золотой порошок", "ゴールデン洗剤", "黄金洗衣液"),
        new("so_skilldata_incomemultiplier_description", "Multiplies total cash earned from all completed wash cycles.", "Tamamlanan tüm yıkama döngülerinden kazanılan toplam parayı katlar.", "Multiplica el dinero total ganado en todos los ciclos de lavado completados.", "Умножает общий денежный доход от всех завершённых циклов стирки.", "完了したすべての洗濯サイクルから得られる合計金額に倍率をかけます。", "使所有已完成洗涤循环赚取的总现金成倍增加。"),
        new("so_skilldata_ironauto_skillname", "Pneumatic Auto-Press", "Pnömatik Otomatik Ütü", "Prensa Neumática Automática", "Пневматический автопресс", "空圧オートプレス", "气动自动熨烫"),
        new("so_skilldata_ironauto_description", "Equips irons with autonomous tracking sensors. Free irons will automatically glide and press clean laundry!", "Ütüleri otonom takip sensörleriyle donatır. Boştaki ütüler otomatik olarak temiz çamaşırlara kayıp ütüler!", "¡Equipa las planchas con sensores autónomos para deslizarse y planchar automáticamente!", "Оснащает утюги автономными датчиками: свободные утюги сами находят и гладят чистое бельё!", "アイロンに自律追尾センサーを搭載し、空いているアイロンが自動で衣類へ滑走してプレスします！", "为熨斗配备自主追踪传感器，空闲熨斗会自动滑向干净衣物进行熨烫！"),
        new("so_skilldata_ironingspeed_skillname", "Rapid Steam Press", "Hızlı Buharlı Pres", "Prensa de Vapor Rápida", "Быстрый паровой пресс", "高速スチームプレス", "急速蒸汽按压"),
        new("so_skilldata_ironingspeed_description", "Reduces active ironing scrub duration across 5 levels. At Level 1, irons rub briefly; at Level 5, pressing is instantaneous!", "5 seviye boyunca ütüleme süresini azaltır. Seviye 1'de kısa süre ovar; Seviye 5'te anında ütüler!", "Reduce la duración del planchado en 5 niveles. ¡Al nivel 5 el planchado es instantáneo!", "Сокращает время глажки на 5 уровнях. На 5-м уровне глажка становится мгновенной!", "5段階でアイロンがけ時間を短縮します。レベル5では瞬時にプレスが完了します！", "在5个等级内缩短熨烫摩擦时间。达到5级时即可瞬间完成熨烫！"),
        new("so_skilldata_ironquality_skillname", "Pressing Precision", "Ütüleme Hassasiyeti", "Precisión de Planchado", "Точность глажки", "プレス精度向上", "精工熨烫"),
        new("so_skilldata_ironquality_description", "Sharpens crease removal precision across 5 levels. Each rank embeds a higher Quality Score into pressed garments!", "5 seviye boyunca kırışıklık giderme hassasiyetini artırır. Her kademe kıyafetlere daha yüksek Kalite Puanı kazandırır!", "Mejora la precisión al quitar arrugas en 5 niveles, otorgando mayor Puntuación de Calidad.", "Повышает качество разглаживания на 5 уровнях, добавляя вещам более высокий балл качества!", "5段階でシワ伸ばしの精度を高め、各ランクごとに衣類へより高い品質スコアを付与します！", "在5个等级内提升除皱精度，每级都会为熨烫衣物注入更高的品质评分！"),
        new("so_skilldata_ironspeed_skillname", "Lightweight Steam Iron", "Hafif Buharlı Ütü", "Plancha de Vapor Ligera", "Лёгкий паровой утюг", "軽量スチームアイロン", "轻量化蒸汽熨斗"),
        new("so_skilldata_ironspeed_description", "Reduces iron friction across 10 levels, significantly increasing mouse dragging and gliding speed.", "10 seviye boyunca ütü sürtünmesini azaltarak fareyle sürükleme ve kayma hızını önemli ölçüde artırır.", "Reduce la fricción de la plancha en 10 niveles, aumentando mucho la velocidad de deslizamiento.", "Снижает трение утюга на 10 уровнях, значительно ускоряя его перемещение и скольжение.", "10段階でアイロンの摩擦を軽減し、マウスドラッグや滑走速度を大幅に向上させます。", "在10个等级内降低熨斗摩擦阻力，显著提升鼠标拖动与滑行速度。"),
        new("so_skilldata_laundryflyspeed_skillname", "Aerodynamic Folding", "Aerodinamik Katlama", "Plegado Aerodinámico", "Аэродинамическая укладка", "空力フォールディング", "空气动力学折叠"),
        new("so_skilldata_laundryflyspeed_description", "Increases the flying speed of collected clothes through the air.", "Toplanan kıyafetlerin havada uçuş hızını artırır.", "Aumenta la velocidad de vuelo de la ropa recogida por el aire.", "Увеличивает скорость полёта собранной одежды по воздуху.", "回収された衣類が空中で飛ぶスピードを上げます。", "提升收集衣物在空中的飞行速度。"),
        new("so_skilldata_laundrythrower_skillname", "Industrial Laundry Fabricator", "Endüstriyel Çamaşır Üretici", "Fabricador Industrial de Ropa", "Промышленный генератор белья", "産業用洗濯物製造機", "工业衣物制造机"),
        new("so_skilldata_laundrythrower_description", "Constructs up to 3 giant industrial machines that synthesize and shoot endless dirty laundry onto the floor automatically!", "Zemine otomatik olarak sınırsız kirli çamaşır sentezleyip fırlatan 3 adede kadar dev endüstriyel makine kurar!", "¡Construye hasta 3 máquinas industriales gigantes que disparan ropa sucia sin parar al suelo!", "Строит до 3 гигантских машин, автоматически выстреливающих бесконечное грязное бельё на пол!", "床に無限の汚れ物を自動生成して射出する巨大な産業機械を最大3台まで建設します！", "建造最多3台巨型工业机器，自动合成并向地面源源不断地发射脏衣服！"),
        new("so_skilldata_laundrythrowerdirtiness_skillname", "Hazardous Chemical Stainer", "Tehlikeli Kimyasal Lekeleme", "Manchador Químico Peligroso", "Химический загрязнитель", "強力ケミカル汚染", "危险化学品染色器"),
        new("so_skilldata_laundrythrowerdirtiness_description", "Injects chemical sludge across 10 levels, heavily increasing dirtiness and detergent payout when washed.", "10 seviye boyunca kimyasal çamur enjekte ederek yıkandığında kirlilik ve deterjan kazancını ciddi oranda artırır.", "Inyecta lodo químico en 10 niveles, aumentando mucho la suciedad y la recompensa de detergente.", "Впрыскивает химический шлам на 10 уровнях, резко повышая загрязнение и награду порошка.", "10段階で化学スラッジを注入し、洗濯時の汚れ度と洗剤報酬を大幅に引き上げます。", "在10个等级内注入化学污泥，清洗时大幅增加脏污度和洗衣液产出。"),
        new("so_skilldata_laundrythrowerinterval_skillname", "Conveyor Overclock", "Konveyör Hız Aşırtma", "Sobrecarga de Cinta", "Разгон конвейера", "コンベアオーバークロック", "传送带超频"),
        new("so_skilldata_laundrythrowerinterval_description", "Overclocks the fabricator's exhaust pipes across 10 levels, drastically increasing laundry production speed.", "10 seviye boyunca üreticinin egzoz borularına hız aşırtma uygulayarak çamaşır üretim hızını artırır.", "Acelera los tubos de escape del fabricador en 10 niveles, aumentando la producción de ropa.", "Разгоняет выпускные трубы генератора на 10 уровнях, резко ускоряя производство белья.", "10段階で製造機の排気パイプをオーバークロックし、洗濯物の生産速度を劇的に上げます。", "在10个等级内对制造机排料管进行超频，大幅提升衣物生产速度。"),
        new("so_skilldata_machinearmor_skillname", "Industrial Reinforced Parts", "Güçlendirilmiş Endüstriyel Parçalar", "Piezas Industriales Reforzadas", "Усиленные детали", "産業用強化パーツ", "工业加固零件"),
        new("so_skilldata_machinearmor_description", "Reinforces internal washer components. Reduces breakdown chance by 20% per level. At Level 5, washers NEVER break down!", "İç yıkama bileşenlerini güçlendirir. Seviye başına arıza ihtimalini %20 azaltır. Seviye 5'te makineler ASLA bozulmaz!", "Refuerza los componentes internos. Reduce la probabilidad de avería un 20% por nivel. ¡Al nivel 5 NUNCA se rompen!", "Усиливает внутренние узлы машин, снижая шанс поломки на 20% за уровень. На 5-м уровне машины НЕ ломаются!", "洗濯機の内部部品を強化し、レベルごとに故障率を20%低下させます。レベル5で一切故障しなくなります！", "加固洗衣机内部组件，每级降低20%故障率。达到5级时洗衣机永不损坏！"),
        new("so_skilldata_machineclone_skillname", "Twin Washer Setup", "Çift Makine Kurulumu", "Doble Lavadora", "Двойная установка машин", "ツイン洗濯機セットアップ", "双洗衣机配置"),
        new("so_skilldata_machineclone_description", "Unlocks an additional industrial washing machine to double your throughput.", "Kapasiteni ikiye katlamak için ek bir endüstriyel çamaşır makinesinin kilidini açar.", "Desbloquea una lavadora industrial adicional para duplicar tu capacidad.", "Открывает дополнительную промышленную стиральную машину, удваивая производительность.", "追加の産業用洗濯機を解放し、処理能力を2倍にします。", "解锁一台额外的工业洗衣机，使吞吐量翻倍。"),
        new("so_skilldata_machinespeed_skillname", "Turbo Spin Motor", "Turbo Sıkma Motoru", "Motor de Centrifugado Turbo", "Турбо-двигатель отжима", "ターボスピンモーター", "涡轮高速电机"),
        new("so_skilldata_machinespeed_description", "Drastically reduces the 8s base washing time. Turns the washer into a jet engine at max level!", "Temel yıkama süresini ciddi oranda düşürür. Maksimum seviyede makineyi adeta bir jet motoruna dönüştürür!", "Reduce drásticamente el tiempo base de lavado. ¡Convierte la lavadora en un motor a reacción!", "Резко сокращает базовое время стирки. На макс. уровне превращает машину в реактивный двигатель!", "基本洗濯時間を大幅に短縮します。最大レベルでは洗濯機がジェットエンジンのような速さになります！", "大幅缩短基础洗涤时间，满级时让洗衣机化身喷气引擎！"),
        new("so_skilldata_magnet_skillname", "Magnetic Collector", "Manyetik Toplayıcı", "Recolector Magnético", "Магнитный сборщик", "マグネットコレクター", "磁力收集器"),
        new("so_skilldata_magnet_description", "Pulls nearby dirty laundry toward your cursor automatically.", "Yakındaki kirli çamaşırları otomatik olarak imlecine doğru çeker.", "Atrae automáticamente la ropa sucia cercana hacia tu cursor.", "Автоматически притягивает ближайшее грязное бельё к вашему курсору.", "近くの汚れた洗濯物をカーソルに向かって自動的に引き寄せます。", "自动将附近的脏衣服吸附到鼠标光标处。"),
        new("so_skilldata_maxgroundlimit_skillname", "Expanded Floor Space", "Genişletilmiş Zemin Alanı", "Espacio de Suelo Ampliado", "Расширенная площадь пола", "フロアスペース拡張", "地面空间扩容"),
        new("so_skilldata_maxgroundlimit_description", "Massively expands floor space up to 1,000 items so fast workers never get blocked!", "Zemin kapasitesini 1,000 eşyaya kadar genişleterek hızlı işçilerin asla tıkanmamasını sağlar!", "¡Amplía el espacio del suelo hasta 1,000 prendas para que los trabajadores nunca se bloqueen!", "Расширяет вместимость пола до 1,000 вещей, чтобы быстрые работники не простаивали!", "床の許容量を最大1,000個まで大幅に拡張し、作業員が詰まらないようにします！", "将地面容量大幅扩展至1,000件，确保高速工人永不卡顿！"),
        new("so_skilldata_moneytshirtchance_skillname", "Laundry Upgrade", "Çamaşır Geliştirmesi", "Mejora de Lavandería", "Улучшение прачечной", "ランドリーアップグレード", "洗衣业务升级"),
        new("so_skilldata_moneytshirtchance_description", "Upgrades laundry operations.", "Çamaşırhane operasyonlarını geliştirir.", "Mejora las operaciones de lavandería.", "Улучшает работу прачечной.", "ランドリーの作業効率をアップグレードします。", "升级洗衣店运营效率。"),
        new("so_skilldata_packagingmachinespeed_skillname", "Hydraulic Packaging Turbo", "Hidrolik Paketleme Turbosu", "Turbo de Empaquetado Hidráulico", "Гидравлическая турбо-упаковка", "油圧梱包ターボ", "液压打包涡轮"),
        new("so_skilldata_packagingmachinespeed_description", "Accelerates garment intake, shortens hydraulic press duration, and speeds up packaged crate sliding.", "Kıyafet alımını hızlandırır, hidrolik pres süresini kısaltır ve paketlenen kasaların kayışını hızlandırır.", "Acelera la entrada de prendas, acorta el prensado hidráulico y agiliza el deslizamiento de cajas.", "Ускоряет приём одежды, сокращает время прессования и ускоряет подачу упакованных ящиков.", "衣類の取り込みを加速し、油圧プレスの時間を短縮して梱包箱の送り出しを高速化します。", "加快衣物接收速度，缩短液压压制时间，并加速成品箱滑出。"),
        new("so_skilldata_pantincomemultiplier_skillname", "Denim Master Wash", "Kot Ustalığı Yıkaması", "Lavado Maestro de Mezclilla", "Мастер-стирка денима", "デニムマスターウォッシュ", "丹宁牛仔精洗"),
        new("so_skilldata_pantincomemultiplier_description", "Massively increases the cash value of washed Pants.", "Yıkanan pantolonların nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de los pantalones lavados.", "Значительно увеличивает денежную стоимость выстиранных брюк.", "洗濯したズボンの売却価格を大幅に引き上げます。", "大幅提升洗净裤子的现金价值。"),
        new("so_skilldata_pillowincomemultiplier_skillname", "Velvet Pillow Fluffing", "Kadife Yastık Kabartma", "Ahuecado de Almohadas de Terciopelo", "Взбивание бархатных подушек", "ベルベット枕仕上げ", "丝绒枕头蓬松护理"),
        new("so_skilldata_pillowincomemultiplier_description", "Massively increases the cash value of washed Pillows.", "Yıkanan yastıkların nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de las almohadas lavadas.", "Значительно увеличивает денежную стоимость выстиранных подушек.", "洗濯した枕の売却価格を大幅に引き上げます。", "大幅提升洗净枕头的现金价值。"),
        new("so_skilldata_robotcleaning_skillname", "Bot Sanitation Module", "Bot Temizlik Modülü", "Módulo de Limpieza para Bots", "Модуль уборки для ботов", "ボット清掃モジュール", "机器人清洁模块"),
        new("so_skilldata_robotcleaning_description", "Equips worker bots with mini scrubbing pads. When no laundry is available, bots actively hunt down and clean muddy floor puddles!", "İşçi botları mini ovma pedleriyle donatır. Çamaşır yokken botlar yerdeki çamurlu su birikintilerini bulup temizler!", "¡Equipa a los bots con almohadillas limpiadoras para limpiar charcos cuando no hay ropa!", "Оснащает ботов мини-щётками: когда белья нет, они сами находят и вытирают грязные лужи!", "ボットにミニ清掃パッドを装備します。洗濯物がない時、床の泥水たまりを探して掃除します！", "为工作机器人配备迷你清洁垫。没有衣物时，机器人会主动寻找并清理地面泥水渍！"),
        new("so_skilldata_shortincomemultiplier_1_skillname", "Designer Skirt Care", "Tasarım Etek Bakımı", "Cuidado de Faldas de Diseño", "Уход за дизайнерскими юбками", "デザイナースカートケア", "设计师裙装护理"),
        new("so_skilldata_shortincomemultiplier_1_description", "Massively increases the cash value of washed Skirts.", "Yıkanan eteklerin nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de las faldas lavadas.", "Значительно увеличивает денежную стоимость выстиранных юбок.", "洗濯したスカートの売却価格を大幅に引き上げます。", "大幅提升洗净裙子的现金价值。"),
        new("so_skilldata_shortincomemultiplier_skillname", "Sport Shorts Treatment", "Spor Şort Bakımı", "Tratamiento de Shorts Deportivos", "Уход за спортивными шортами", "スポーツショーツケア", "运动短裤护理"),
        new("so_skilldata_shortincomemultiplier_description", "Massively increases the cash value of washed Shorts.", "Yıkanan şortların nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de los pantalones cortos lavados.", "Значительно увеличивает денежную стоимость выстиранных шорт.", "洗濯したショートパンツの売却価格を大幅に引き上げます。", "大幅提升洗净短裤的现金价值。"),
        new("so_skilldata_skill_critcash_skillname", "Lucky Pocket Change", "Şanslı Cep Bozukluğu", "Cambio de Bolsillo de la Suerte", "Счастливая мелочь в кармане", "ラッキーポケットマネー", "幸运口袋零钱"),
        new("so_skilldata_skill_critcash_description", "Grants a chance to earn double cash when collecting or washing laundry.", "Çamaşır toplarken veya yıkarken iki kat para kazanma şansı verir.", "Otorga la probabilidad de ganar el doble de dinero al recoger o lavar ropa.", "Даёт шанс заработать двойные деньги при сборе или стирке белья.", "洗濯物の回収時や洗濯時に2倍のお金を獲得するチャンスを与えます。", "收集或清洗衣物时有几率获得双倍现金。"),
        new("so_skilldata_skill_instantwash_skillname", "Flash Wash Cycle", "Şimşek Yıkama Döngüsü", "Ciclo de Lavado Relámpago", "Мгновенная стирка", "フラッシュ洗濯サイクル", "闪电洗涤循环"),
        new("so_skilldata_skill_instantwash_description", "Grants a chance for washing machines to finish their cycle instantly!", "Çamaşır makinelerinin yıkama döngüsünü anında tamamlama şansı verir!", "¡Otorga la probabilidad de que las lavadoras terminen su ciclo al instante!", "Даёт стиральным машинам шанс завершить цикл стирки мгновенно!", "洗濯機が洗濯サイクルを瞬時に完了させるチャンスを与えます！", "使洗衣机有几率瞬间完成洗涤循环！"),
        new("so_skilldata_socksmultiplier_skillname", "Luxury Sock Care", "Lüks Çorap Bakımı", "Cuidado de Calcetines de Lujo", "Уход за элитными носками", "高級ソックスケア", "奢华袜品护理"),
        new("so_skilldata_socksmultiplier_description", "Massively increases the cash value of washed Socks.", "Yıkanan çorapların nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de los calcetines lavados.", "Значительно увеличивает денежную стоимость выстиранных носков.", "洗濯した靴下の売却価格を大幅に引き上げます。", "大幅提升洗净袜子的现金价值。"),
        new("so_skilldata_tigerpostincomemultiplier_skillname", "Exotic Tiger Pelt Polish", "Egzotik Kaplan Postu Cilası", "Pulido Exótico de Piel de Tigre", "Полировка экзотической шкуры тигра", "エキゾチック虎皮ポリッシュ", "珍稀虎皮抛光"),
        new("so_skilldata_tigerpostincomemultiplier_description", "Skyrockets the payout of rare Tiger Pelts for ultimate endgame grind!", "Nadir kaplan postlarının getirisini zirveye taşıyarak oyun sonu kazancını uçurur!", "¡Dispara las ganancias de las pieles de tigre raras al máximo!", "Взвинчивает выплаты за редкие тигровые шкуры до небес!", "レアなトラの毛皮の報酬を急上昇させ、終盤の稼ぎを最大化します！", "让稀有虎皮的收益飙升，助力终局冲刺！"),
        new("so_skilldata_tigerthrowspeed_skillname", "Feral Tiger Instinct", "Vahşi Kaplan İçgüdüsü", "Instinto de Tigre Salvaje", "Инстинкт дикого тигра", "野生のトラの本能", "野性猛虎本能"),
        new("so_skilldata_tigerthrowspeed_description", "Makes tigers drop rare pelts at a frantic, high-speed pace.", "Kaplanların nadir postları çılgın ve yüksek bir hızda bırakmasını sağlar.", "Hace que los tigres suelten pieles raras a un ritmo frenético.", "Заставляет тигров сбрасывать редкие шкуры в бешеном темпе.", "トラがレアな毛皮を猛烈なハイペースで落とすようになります。", "让老虎以狂热的高速掉落稀有虎皮。"),
        new("so_skilldata_transfermachinecapacity_skillname", "Reinforced Storage Hopper", "Güçlendirilmiş Depolama Haznesi", "Tolva de Almacenamiento Reforzada", "Усиленный бункер хранения", "強化ストレージホッパー", "加固储料斗"),
        new("so_skilldata_transfermachinecapacity_description", "Expands internal hopper storage capacity, preventing queue blockages during peak operational surges.", "İç hazne depolama kapasitesini genişleterek yoğun anlarda kuyruk tıkanmalarını önler.", "Amplía la capacidad de la tolva interna, evitando atascos en horas pico.", "Расширяет вместимость внутреннего бункера, предотвращая заторы в пиковые нагрузки.", "内部ホッパーの貯蔵容量を拡張し、ピーク時のキュー詰まりを防ぎます。", "扩大内部料斗存储容量，防止高峰期队列堵塞。"),
        new("so_skilldata_transfermachinespeed_skillname", "High-Speed Pneumatic Tubes", "Yüksek Hızlı Pnömatik Borular", "Tubos Neumáticos de Alta Velocidad", "Высокоскоростные пневмотрубы", "高速エアシューター管", "高速气动管道"),
        new("so_skilldata_transfermachinespeed_description", "Overclocks pneumatic transfer tubes, drastically increasing item throughput to match end-game catapult speeds.", "Pnömatik aktarım borularını hızlandırarak eşya akışını oyun sonu mancınık hızlarına yetiştirir.", "Acelera los tubos neumáticos para igualar las velocidades máximas de catapulta.", "Разгоняет пневмотрубы передачи, резко увеличивая пропускную способность.", "空圧転送チューブを強化し、終盤のカタパルト速度に追いつく処理能力を実現します。", "超频气动传输管道，大幅提升物品吞吐量以匹配终局弹射速度。"),
        new("so_skilldata_truckspeed_skillname", "Express Courier Logistics", "Ekspres Kurye Lojistiği", "Logística de Mensajería Exprés", "Экспресс-логистика курьеров", "エクスプレス配送ロジスティクス", "特快物流调度"),
        new("so_skilldata_truckspeed_description", "Improves truck logistics! Levels 1-5 increase truck movement speed by up to 80% and heavily reduce waiting delays.", "TIR lojistiğini geliştirir! Seviye 1-5 arası hareket hızını %80'e kadar artırır ve bekleme sürelerini kısaltır.", "¡Mejora la logística de camiones! Aumenta la velocidad hasta un 80% y reduce esperas.", "Улучшает логистику грузовиков! Уровни 1–5 повышают скорость до 80% и сокращают простои.", "トラック物流を改善！レベル1〜5で移動速度が最大80%上昇し、待機時間を大幅に短縮します。", "优化货车物流！1至5级最高提升80%移动速度并大幅减少等待延迟。"),
        new("so_skilldata_trucpayoutquality_skillname", "Premium Shipping Contracts", "Özel Nakliye Sözleşmeleri", "Contratos de Envío Premium", "Премиум-контракты на доставку", "プレミアム配送契約", "高级货运合同"),
        new("so_skilldata_trucpayoutquality_description", "Renegotiate your shipping contracts! Levels 1-5 gradually remove the shipping penalties, maximizing your final payload cash!", "Nakliye sözleşmelerini yenile! Seviye 1-5 arası kesintileri kaldırarak teslimat kazancını zirveye çıkarır!", "¡Renegocia tus contratos! Los niveles 1-5 eliminan penalizaciones y maximizan tus ganancias.", "Пересмотрите контракты на доставку! Уровни 1–5 убирают штрафы и максимизируют прибыль!", "配送契約を再交渉！レベル1〜5でペナルティを段階的に撤廃し、最終報酬を最大化します！", "重新谈判货运合同！1至5级逐步免除运费扣减，最大化最终交货收益！"),
        new("so_skilldata_tshirtmultiplier_skillname", "Crisp T-Shirt Press", "Jilet Gibi Tişört Ütüsü", "Planchado Impecable de Camisetas", "Идеальная глажка футболок", "パリッとTシャツプレス", "挺括T恤熨烫"),
        new("so_skilldata_tshirtmultiplier_description", "Massively increases the cash value of washed T-Shirts.", "Yıkanan tişörtlerin nakit değerini büyük ölçüde artırır.", "Aumenta enormemente el valor en efectivo de las camisetas lavadas.", "Значительно увеличивает денежную стоимость выстиранных футболок.", "洗濯したTシャツの売却価格を大幅に引き上げます。", "大幅提升洗净T恤的现金价值。"),
        new("so_skilldata_washingmachineupgrade_skillname", "Heavy-Duty Drum", "Ağır Hizmet Tamburu", "Tambor de Alta Resistencia", "Усиленный барабан", "ヘビーデューティードラム", "重型大容量滚筒"),
        new("so_skilldata_washingmachineupgrade_description", "Expands the 5-item drum capacity up to a massive 150-item industrial load.", "Tambur kapasitesini 150 eşyalık devasa endüstriyel yüke kadar genişletir.", "Amplía la capacidad del tambor hasta una carga industrial de 150 prendas.", "Расширяет вместимость барабана до огромной промышленной загрузки в 150 вещей.", "ドラム容量を最大150個の産業用大容量まで拡張します。", "将滚筒容量扩展至150件的巨型工业级装载量。"),
        new("so_skilldata_workerthrowspeed_skillname", "Worker Adrenaline", "İşçi Adrenalini", "Adrenalina de Trabajador", "Адреналин работников", "ワーカーアドレナリン", "工人肾上腺素"),
        new("so_skilldata_workerthrowspeed_description", "Boosts human worker throwing speed into an unstoppable laundry storm.", "İnsan işçilerin atış hızını durdurulamaz bir çamaşır fırtınasına dönüştürür.", "Impulsa la velocidad de lanzamiento de los trabajadores en una tormenta imparable.", "Ускоряет броски рабочих-людей до неудержимого шторма белья.", "人間作業員の投擲速度を強化し、止まらない洗濯物の嵐を生み出します。", "提升人类工人的抛扔速度，掀起势不可挡的衣物风暴。"),

        // --- KOD İÇİ DİNAMİK METİNLER ---
        new("code_basketmanager", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}"),
        new("code_dryerroommanager", "Dryer Storage: {0}", "Kurutma Deposu: {0}", "Almacén de Secado: {0}", "Склад сушилки: {0}", "乾燥保管庫: {0}", "烘干存储: {0}"),
        new("code_floordirtmanager", "DIRT: %{0}", "KİR: %{0}", "SUCIEDAD: %{0}", "ГРЯЗЬ: %{0}", "汚れ: %{0}", "脏污度: %{0}"),
        new("code_gamemanagerui", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}", "{0:00}:{1:00}:{2:00}"),
        new("code_gamemanagerui_2", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}", "{0:00}:{1:00}"),
        new("code_gamemanagerui_3", "{0}$", "{0}$", "{0}$", "{0}$", "{0}$", "{0}$"),
        new("code_gamemanagerui_4", "{0}", "{0}", "{0}", "{0}", "{0}", "{0}"),
        new("code_gamemanagerui_5", "Collected: {0}", "Toplanan: {0}", "Recogido: {0}", "Собрано: {0}", "回収数: {0}", "已收集: {0}"),
        new("code_gamemanagerui_6", "XP: {0}", "DP: {0}", "EXP: {0}", "ОПЫТ: {0}", "XP: {0}", "经验: {0}"),
        new("code_gamemanagerui_7", "${0}", "${0}", "${0}", "${0}", "${0}", "${0}"),
        new("code_gamemanagerui_8", "All Unlocked!", "Hepsi Açıldı!", "¡Todo Desbloqueado!", "Всё открыто!", "すべて解放済み！", "已全部解锁！"),
        new("code_gamemanagerui_9", "MAXED", "MAKS", "MÁXIMO", "МАКС.", "MAX", "已满级"),
        new("code_gamemanagerui_10", "LOCKED", "KİLİTLİ", "BLOQUEADO", "ЗАКРЫТО", "ロック中", "未解锁"),
        new("code_gamemanagerui_11", "ROOM LOCKED", "ODA KİLİTLİ", "SALA BLOQUEADA", "КОМНАТА ЗАКРЫТА", "部屋ロック中", "房间未解锁"),
        new("code_gamemanagerui_12", "ACQUIRED", "ALINDI", "ADQUIRIDO", "КУПЛЕНО", "取得済み", "已拥有"),
        new("code_gamemanagerui_13", "New!\n{0}", "Yeni!\n{0}", "¡Nuevo!\n{0}", "Новое!\n{0}", "新着！\n{0}", "新解锁！\n{0}"),
        new("code_gamemanagerui_14", "Need\n${0}", "Gereken\n${0}", "Falta\n${0}", "Нужно\n${0}", "不足\n${0}", "需要\n${0}"),
        new("code_goldenlaundrymanager", "FRENZY! {0:F1}s", "ÇILGINLIK! {0:F1}sn", "¡FRENESÍ! {0:F1}s", "БЕЗУМИЕ! {0:F1}с", "フィーバー！ {0:F1}秒", "狂热时刻！ {0:F1}秒"),
        new("code_machinesequentialupgrade", "<b>Machine</b>\n<color=yellow>ALL MAX!</color>", "<b>Makine</b>\n<color=yellow>TÜMÜ MAX!</color>", "<b>Máquina</b>\n<color=yellow>¡TODO AL MÁX!</color>", "<b>Машина</b>\n<color=yellow>ВСЁ МАКС.!</color>", "<b>洗濯機</b>\n<color=yellow>すべてMAX！</color>", "<b>洗衣机</b>\n<color=yellow>全部满级！</color>"),
        new("code_machinesequentialupgrade_2", "<b>{0}</b>\n<color=yellow>Special Ability</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Özel Yetenek</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Habilidad Especial</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>Особый навык</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>特殊能力</color>\n<color=green>${1}</color>", "<b>{0}</b>\n<color=yellow>特殊能力</color>\n<color=green>${1}</color>"),
        new("code_machinesequentialupgrade_3", "<b>{0}</b>\nLvl: {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nSvy: {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nNvl: {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nУр: {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\nLv: {1}/{2}\n<color=green>${3}</color>", "<b>{0}</b>\n等级: {1}/{2}\n<color=green>${3}</color>"),
        new("code_machinesequentialupgrade_4", "<b>{0}</b>\n<color=red>INSUFFICIENT!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>YETERSİZ!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>¡INSUFICIENTE!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>НЕ ХВАТАЕТ!</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>残高不足！</color>\n<color=red>${1}</color>", "<b>{0}</b>\n<color=red>资金不足！</color>\n<color=red>${1}</color>"),
        new("code_newlaundrybutton", "All Laundries\n<color=yellow>UNLOCKED!</color>", "Tüm Çamaşırlar\n<color=yellow>AÇILDI!</color>", "Toda la Ropa\n<color=yellow>¡DESBLOQUEADA!</color>", "Всё бельё\n<color=yellow>ОТКРЫТО!</color>", "全洗濯物\n<color=yellow>解放済み！</color>", "所有衣物\n<color=yellow>已解锁！</color>"),
        new("code_newlaundrybutton_2", "Unlock: <b>{0}</b>\n<color=green>${1}</color>", "Kilidi Aç: <b>{0}</b>\n<color=green>${1}</color>", "Desbloquear: <b>{0}</b>\n<color=green>${1}</color>", "Открыть: <b>{0}</b>\n<color=green>${1}</color>", "解放: <b>{0}</b>\n<color=green>${1}</color>", "解锁: <b>{0}</b>\n<color=green>${1}</color>"),
        new("code_newlaundrybutton_3", "<color=green>Unlocked!</color>\n<b>{0}</b>", "<color=green>Açıldı!</color>\n<b>{0}</b>", "<color=green>¡Desbloqueado!</color>\n<b>{0}</b>", "<color=green>Открыто!</color>\n<b>{0}</b>", "<color=green>解放完了！</color>\n<b>{0}</b>", "<color=green>已解锁！</color>\n<b>{0}</b>"),
        new("code_newlaundrybutton_4", "Need\n<color=white>${0}</color>", "Gereken\n<color=white>${0}</color>", "Falta\n<color=white>${0}</color>", "Нужно\n<color=white>${0}</color>", "不足\n<color=white>${0}</color>", "需要\n<color=white>${0}</color>"),
        new("code_packagingmachine", "{0} (LOCKED)", "{0} (KİLİTLİ)", "{0} (BLOQUEADO)", "{0} (ЗАКРЫТО)", "{0} (ロック中)", "{0} (未解锁)"),
        new("code_packagingmachine_2", "{0}/{1} (FULL)", "{0}/{1} (DOLU)", "{0}/{1} (LLENO)", "{0}/{1} (ПОЛНО)", "{0}/{1} (満杯)", "{0}/{1} (已满)"),
        new("code_randomupgrade", "ALL MAX!", "TÜMÜ MAX!", "¡TODO AL MÁX!", "ВСЁ МАКС.!", "すべてMAX！", "全部满级！"),
        new("code_randomupgrade_2", "{0} +1", "{0} +1", "{0} +1", "{0} +1", "{0} +1", "{0} +1"),
        new("code_roomunlockzone", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}", "<color=#FF5252>{0}</color>\n{1}"),
        new("code_washingmachine", "<color=yellow>READY!</color>", "<color=yellow>HAZIR!</color>", "<color=yellow>¡LISTO!</color>", "<color=yellow>ГОТОВО!</color>", "<color=yellow>準備完了！</color>", "<color=yellow>准备就绪！</color>"),
        new("code_washingmachine_2", "{0:F1}s", "{0:F1}sn", "{0:F1}s", "{0:F1}с", "{0:F1}秒", "{0:F1}秒"),
        new("code_washingmachine_3", "<color=red>BROKEN</color>", "<color=red>BOZUK</color>", "<color=red>AVERIADO</color>", "<color=red>СЛОМАНО</color>", "<color=red>故障中</color>", "<color=red>已损坏</color>"),
        new("code_skilltreegraphtooltip1", "Level {0}/{1}", "Seviye {0}/{1}", "Nivel {0}/{1}", "Уровень {0}/{1}", "レベル {0}/{1}", "等级 {0}/{1}"),
        new("code_skilltreegraphtooltip1_2", "<color=#00FF66>MAX LEVEL</color>", "<color=#00FF66>MAKS SEVİYE</color>", "<color=#00FF66>NIVEL MÁXIMO</color>", "<color=#00FF66>МАКС. УРОВЕНЬ</color>", "<color=#00FF66>最大レベル</color>", "<color=#00FF66>已达满级</color>"),
        new("code_skilltreegraphtooltip1_3", "<color=#FF3333>Locked: Unlock {0} First!</color>", "<color=#FF3333>Kilitli: Önce {0} Aç!</color>", "<color=#FF3333>Bloqueado: ¡Desbloquea {0} primero!</color>", "<color=#FF3333>Закрыто: Сначала откройте {0}!</color>", "<color=#FF3333>ロック中: 先に{0}を解放！</color>", "<color=#FF3333>未解锁：请先解锁 {0}！</color>"),
        new("code_skilltreegraphtooltip1_4", "<color=#FF3333>LOCKED: PREREQUISITES NOT MET!</color>", "<color=#FF3333>KİLİTLİ: ÖNKOŞULLAR SAĞLANMADI!</color>", "<color=#FF3333>BLOQUEADO: ¡REQUISITOS INCOMPLETOS!</color>", "<color=#FF3333>ЗАКРЫТО: НЕ ВЫПОЛНЕНЫ УСЛОВИЯ!</color>", "<color=#FF3333>ロック中: 前提条件未達成！</color>", "<color=#FF3333>未解锁：未满足前置条件！</color>"),
        new("code_skilltreegraphtooltip1_5", "Cost: <color={0}>${1}</color>", "Bedel: <color={0}>${1}</color>", "Costo: <color={0}>${1}</color>", "Цена: <color={0}>${1}</color>", "コスト: <color={0}>${1}</color>", "花费: <color={0}>${1}</color>"),

        // --- EKSTRA DİNAMİK İFADELER ---
        new("ui_quest_claim", "CLAIM!", "AL!", "¡RECLAMAR!", "ЗАБРАТЬ!", "受取！", "领取！"),
        new("popup_dried", "DRIED!", "KURUDU!", "¡SECO!", "ВЫСУШЕНО!", "乾燥完了！", "已烘干！"),
        new("popup_instant_wash", "INSTANT WASH!", "ANINDA YIKAMA!", "¡LAVADO INSTANTÁNEO!", "МГНОВЕННАЯ СТИРКА!", "瞬間洗濯！", "瞬间洗涤！"),
        new("popup_detergent", "+{0} Detergent", "+{0} Deterjan", "+{0} Detergente", "+{0} Порошок", "+{0} 洗剤", "+{0} 洗衣液"),
        new("room_unlock_first", "Unlock {0} First", "Önce {0} Aç", "Desbloquea {0} Primero", "Сначала откройте {0}", "先に{0}を解放", "请先解锁 {0}"),
        new("room_cond_machines", "Machines: {0}/{1}", "Makineler: {0}/{1}", "Máquinas: {0}/{1}", "Машины: {0}/{1}", "洗濯機: {0}/{1}", "洗衣机: {0}/{1}"),
        new("room_cond_workers", "Workers: {0}/{1}", "İşçiler: {0}/{1}", "Trabajadores: {0}/{1}", "Работники: {0}/{1}", "作業員: {0}/{1}", "工人: {0}/{1}"),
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
        Debug.Log($"<color=green><b>[LOCALIZATION]</b></color> 6 dil dosyası (en, tr, es, ru, ja, zh) ve <b>_all_languages_unique_chars.txt</b> ({sortedChars.Count} benzersiz karakter) oluşturuldu!");
    }
}
#endif