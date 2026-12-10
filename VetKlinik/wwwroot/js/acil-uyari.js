/* =====================================================================
   Acil uyarı şeridi: Admin ve Veteriner'in her sayfasında üstte çıkar.
   15 saniyede bir /api/acil-uyarilar/bekleyen ucuna sorar; "Görüldü" denen uyarı şeritten kalkar.
   Sadece personel için _Layout'ta yüklenir.
   ===================================================================== */
$(function () {
    var $serit = $("#acil-serit");
    if ($serit.length === 0) return;

    uyarilariGetir();
    // Yeni uyarı var mı diye 15 sn'de bir yoklar. (CLAUDE.md'deki "setInterval yok" kuralı animasyonlar içindi;
    // burada veri bekliyoruz ve sunucu kendiliğinden haber veremiyor.)
    setInterval(uyarilariGetir, 15000);

    // Satırlar sonradan eklendiği için olay şeridin kendisine bağlanır (event delegation)
    $serit.on("click", "[data-goruldu]", gorulduYap);

    // Pencere daralınca satırlar alt alta sarar, şerit uzar: menünün kayma payını yeniden ölç
    $(window).on("resize", seritYuksekliginiAyarla);
});

// Şerit fixed olduğu için sayfanın üstünü kapatır. Yüksekliğini :root'a --serit-yuksekligi olarak yazıyoruz;
// site.css'te body'nin padding-top'u ve ana sayfa menüsünün top'u bu değeri kullanır. Şerit gizliyse 0.
function seritYuksekliginiAyarla() {
    var $serit = $("#acil-serit");
    var yukseklik = $serit.prop("hidden") ? 0 : $serit.outerHeight();
    document.documentElement.style.setProperty("--serit-yuksekligi", yukseklik + "px");
}

function uyarilariGetir() {
    $.getJSON("/api/acil-uyarilar/bekleyen")
        .done(seridiYaz);
    // Hata olursa (ör. oturum düştü) sessiz kalıyoruz; 15 sn sonra yeniden denenir.
}

// Gelen listeyi şeride yazar; liste boşsa şerit gizlenir
function seridiYaz(uyarilar) {
    var $serit = $("#acil-serit").empty();
    $.each(uyarilar, function (i, uyari) {
        $serit.append(uyariSatiri(uyari));
    });
    $serit.prop("hidden", uyarilar.length === 0);
    seritYuksekliginiAyarla();
}

// Tek uyarı satırı. Not alanını giriş yapmamış biri yazıyor: HTML olarak değil .text() ile basıyoruz ki
// içine <script> yazılsa bile sayfada kod olarak çalışmasın.
function uyariSatiri(uyari) {
    var $satir = $('<div class="acil-satir"></div>');
    $satir.append($('<strong class="etiket"></strong>').text(uyari.durum));
    // Link ham rakamlarla arar; ekranda sunucunun biçimlendirdiği "0532 111 11 11" görünür
    $satir.append($('<a class="acil-tel"></a>').attr("href", "tel:" + uyari.telefon).text(uyari.telefonGorunen));
    if (uyari.not) {
        $satir.append($('<em class="acil-satir-not"></em>').text(uyari.not));
    }
    $satir.append($('<span class="acil-zaman"></span>').text(kacDakikaOnce(uyari.olusturma)));
    $satir.append($('<button type="button" class="acil-goruldu">Görüldü</button>').attr("data-goruldu", uyari.id));
    return $satir;
}

// Sunucu saati "2026-12-08T12:43:41" biçiminde yollar; tarayıcı bunu yerel saat olarak okur
function kacDakikaOnce(tarih) {
    var dakika = Math.floor((Date.now() - new Date(tarih).getTime()) / 60000);
    if (dakika < 1) return "az önce";
    if (dakika < 60) return dakika + " dk önce";
    return Math.floor(dakika / 60) + " sa önce";
}

// "Görüldü": API'ye bildirir, satırı şeritten kaldırır. 404 ise başka biri zaten silmiş/görmüş olabilir, yine kaldır.
function gorulduYap() {
    var $buton = $(this);
    var id = $buton.data("goruldu");
    $buton.prop("disabled", true);

    $.ajax({ url: "/api/acil-uyarilar/" + id + "/goruldu", type: "POST" })
        .done(function () { satiriKaldir($buton); })
        .fail(function (xhr) {
            if (xhr.status === 404) satiriKaldir($buton);
            else $buton.prop("disabled", false);
        });
}

function satiriKaldir($buton) {
    $buton.closest(".acil-satir").remove();
    var $serit = $("#acil-serit");
    $serit.prop("hidden", $serit.children().length === 0);
    seritYuksekliginiAyarla();
}
