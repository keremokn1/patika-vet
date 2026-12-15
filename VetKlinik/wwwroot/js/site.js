// Sitenin genel jQuery kodları: formlar ve REST API çağrıları ($.getJSON).

// ----- Türkçe ondalık sayılar (4,5 kg gibi) -----
// Sunucu Türkçe çalıştığı için "4,5" doğru okunur, "4.5" ise 45 olur (Türkçede nokta binlik ayracıdır).
// jQuery Validation ise varsayılan olarak sadece "4.5" kabul eder. Bu iki kuralı virgüllü sayıya göre değiştiriyoruz.
// $(function) içinde: doğrulama kütüphanesi sayfanın sonunda yüklendiği için ancak sayfa hazır olunca erişilebilir.
$(function () {
    if (!$.validator) return;   // doğrulama scripti olmayan sayfalarda bir şey yapma

    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?\d+(,\d+)?$/.test(deger);
    };

    $.validator.methods.range = function (deger, eleman, sinirlar) {
        var sayi = parseFloat(deger.replace(",", "."));
        return this.optional(eleman) || (sayi >= sinirlar[0] && sayi <= sinirlar[1]);
    };

    // Tarih kutularındaki max/min attribute'ları (ör. doğum tarihi bugünden sonra olamaz) için
    // kütüphanenin İngilizce mesajı ("Please enter a value less than or equal to ...") yerine Türkçe mesaj
    $.validator.messages.max = function (sinir) { return tarihMetni(sinir) + " veya daha önceki bir tarih girin."; };
    $.validator.messages.min = function (sinir) { return tarihMetni(sinir) + " veya daha sonraki bir tarih girin."; };
});

// "2026-12-04" → "04.12.2026" (tarih değilse olduğu gibi döner)
function tarihMetni(deger) {
    var parcalar = String(deger).split("-");
    return parcalar.length === 3 ? parcalar[2] + "." + parcalar[1] + "." + parcalar[0] : deger;
}


// ----- 06 / Randevu Al: boş saatler REST API'den -----
// Hizmet veya tarih değişince /api/veterinerler/uygun ucu çağrılır, gelen JSON saat kutucuklarına çevrilir.
$(function () {
    if ($("#randevuFormu").length === 0) return;   // randevu sayfası değilse bir şey yapma

    // Hayvan da dinleniyor: seçilen hayvanın başka randevusu olan saatler listeden çıksın
    $("#EvcilHayvanId, #HizmetId, #Tarih").on("change", saatleriGetir);
    saatleriGetir();   // form hatayla geri döndüyse hizmet ve tarih zaten seçili olabilir
});

// Her istekte artan sayaç. Kullanıcı tarihi hızlı değiştirince birden çok istek aynı anda yolda olur;
// eski istek geç dönerse yeni listenin üstüne yazmasın diye sadece EN SON isteğin cevabını kullanırız.
var sonIstekNo = 0;

function saatleriGetir() {
    sonIstekNo++;
    var buIstekNo = sonIstekNo;

    var hizmetId = $("#HizmetId").val();
    var tarih = $("#Tarih").val();   // tarih kutusu her zaman "2026-12-10" biçiminde verir
    var hayvanId = $("#EvcilHayvanId").val();
    var $alan = $("#saatAlani");

    if (!hizmetId || !tarih) {
        alanaNotYaz("Önce hizmet ve tarih seçin; boş saatler burada listelenecek.");
        return;
    }

    alanaNotYaz("Boş saatler aranıyor…");
    var parametreler = { hizmetId: hizmetId, tarih: tarih };
    if (hayvanId) parametreler.evcilHayvanId = hayvanId;   // hayvan seçilmediyse gönderme (tüm boş saatler gelir)

    $.getJSON($alan.data("adres"), parametreler)
        .done(function (hekimler) {
            if (buIstekNo !== sonIstekNo) return;   // bu arada yeni bir seçim yapılmış: eski cevabı at
            saatleriYaz(hekimler, tarih);
        })
        .fail(function (xhr) {
            if (buIstekNo !== sonIstekNo) return;
            // 400/404 cevaplarında sunucu { mesaj: "..." } döndürür
            var mesaj = xhr.responseJSON && xhr.responseJSON.mesaj;
            alanaNotYaz(mesaj || "Saatler alınamadı, lütfen sayfayı yenileyin.");
        });
}

// Her hekim bir satır: adı ve altında saat kutucukları. Kutucuk = gizli radio + görünen label (seçilince CSS ile dolar).
function saatleriYaz(hekimler, tarih) {
    var $alan = $("#saatAlani").empty();
    if (hekimler.length === 0) {
        alanaNotYaz(tarihMetni(tarih) + " için boş saat bulunamadı. Başka bir gün deneyin.");
        return;
    }

    var oncekiSecim = $("#randevuFormu").attr("data-secim");
    $.each(hekimler, function (i, hekim) {
        var $kutular = $('<div class="saat-kutulari"></div>');
        $.each(hekim.saatler, function (j, saat) {
            var deger = hekim.veterinerId + "|" + saat;   // "3|10:30": hekim ve saat tek seçenekte, karışamaz
            var kutuId = "saat-" + hekim.veterinerId + "-" + saat.replace(":", "");
            $("<input>", { type: "radio", name: "Secim", id: kutuId, value: deger, "class": "saat-secim" })
                .prop("checked", deger === oncekiSecim)
                .appendTo($kutular);
            $("<label>", { "for": kutuId, "class": "saat-kutu", text: saat }).appendTo($kutular);
        });

        // .text() kullanıyoruz (.html değil): veritabanından gelen isim HTML olarak çalıştırılmasın
        var $satir = $('<div class="hekim-saatleri"></div>');
        $('<div class="hekim-adi"></div>').text(hekim.adSoyad).appendTo($satir);
        $satir.append($kutular).appendTo($alan);
    });
}

function alanaNotYaz(metin) {
    $("#saatAlani").empty().append($('<p class="form-not"></p>').text(metin));
}

// ----- 09 / RAPORLAR: hizmet raporu -----
// Tablo sunucuda çizilmez: /api/raporlar/hizmetler ucundan JSON gelir, satırları jQuery ile kurarız.
// Grafik kütüphanesi yok; her değerin yanında, en büyük değere oranla genişliği ayarlanan bir CSS çubuğu var.
$(function () {
    var $alan = $("#hizmetRaporu");
    if ($alan.length === 0) return;   // rapor sayfası değilse bir şey yapma

    $.getJSON($alan.data("adres"))
        .done(raporuYaz)
        .fail(function () {
            $alan.html('<p class="soluk">Rapor alınamadı, lütfen sayfayı yenileyin.</p>');
        });
});

function raporuYaz(satirlar) {
    var $alan = $("#hizmetRaporu").empty();
    if (satirlar.length === 0) {
        $alan.append('<p class="soluk">Henüz hizmet yok.</p>');
        return;
    }

    // Çubukların %100'ü en büyük değer olsun (hepsi 0 ise 1 alıp sıfıra bölmeyi önlüyoruz)
    var enCokRandevu = Math.max(1, Math.max.apply(null, satirlar.map(function (s) { return s.randevuSayisi; })));
    var enCokCiro = Math.max(1, Math.max.apply(null, satirlar.map(function (s) { return s.tamamlananCiro; })));

    var $govde = $("<tbody></tbody>");
    var toplamRandevu = 0, toplamCiro = 0;
    $.each(satirlar, function (i, s) {
        $govde.append($("<tr></tr>")
            .append($("<td></td>").text(s.hizmetAdi))   // .text(): ad HTML olarak yorumlanmasın
            .append(cubukHucresi(s.randevuSayisi, enCokRandevu, s.randevuSayisi))
            .append(cubukHucresi(s.tamamlananCiro, enCokCiro, paraYaz(s.tamamlananCiro))));
        toplamRandevu += s.randevuSayisi;
        toplamCiro += s.tamamlananCiro;
    });

    $("<table class=\"table tablo-koyu rapor-tablosu align-middle\"></table>")
        .append("<thead><tr><th>Hizmet</th><th>Randevu sayısı</th><th>Tamamlanan Ciro</th></tr></thead>")
        .append($govde)
        .append($("<tfoot></tfoot>").append($("<tr></tr>")
            .append("<td>Toplam</td>")
            .append($("<td></td>").text(toplamRandevu))
            .append($("<td></td>").text(paraYaz(toplamCiro)))))
        .appendTo($("<div class=\"table-responsive\"></div>").appendTo($alan));
}

// Değerin yanında yatay çubuk: genişlik = değer / en büyük değer (yüzde)
function cubukHucresi(deger, enBuyuk, yazi) {
    var yuzde = Math.round(deger / enBuyuk * 100);
    var $cubuk = $('<span class="rapor-cubuk"><span></span></span>');
    $cubuk.children().css("width", yuzde + "%");
    return $("<td></td>").append($cubuk).append($('<span class="rapor-deger"></span>').text(yazi));
}

// 12450.5 → "12.450,50 ₺" (Türkçe binlik ve kuruş ayracı)
function paraYaz(sayi) {
    return sayi.toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " ₺";
}

// ----- 07 / PROFİL: "Kopyala" butonları -----
// data-hedef ile gösterilen alanın içeriğini panoya kopyalar; buton 1.5 sn "Kopyalandı ✓" yazar.
$(document).on("click", ".kopyala-btn", function () {
    var $buton = $(this);
    var metin = $($buton.data("hedef")).val();

    navigator.clipboard.writeText(metin).then(function () {
        $buton.text("Kopyalandı ✓");
        setTimeout(function () { $buton.text("Kopyala"); }, 1500);
    });
});
