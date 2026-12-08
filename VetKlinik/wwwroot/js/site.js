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

function saatleriGetir() {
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
            saatleriYaz(hekimler, tarih);
        })
        .fail(function (xhr) {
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
