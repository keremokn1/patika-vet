/* =====================================================================
   Patika asistanı: karakter hareketleri ve diyalog (/Asistan sayfası).
   Haplar gerçek veriyi REST API'den jQuery ile çeker (/api/hizmetler, /api/hayvanlar,
   /api/veterinerler/uygun, /api/randevular). Kurallar sunucudaki servislerde; burada sadece gösterim var.
   ===================================================================== */
(function () {
  "use strict";

  const azalt = window.matchMedia("(prefers-reduced-motion: reduce)");
  const mobil = window.matchMedia("(max-width: 991.98px)");
  // Kısaltma: id ile element bulur. ($ adını jQuery kullandığı için "el" dedik.)
  const el = (id) => document.getElementById(id);
  const svg = el("patika");
  const parca = {
    kafa: el("kafa"), kabuk: el("kabuk"), yuz: el("yuz"), namlu: el("namlu"),
    gozler: el("gozler"), yansima: el("yansima"), golge: el("kafa-golge"),
    govde: el("govde"), kulakSol: el("kulak-sol"), kulakSag: el("kulak-sag")
  };
  const gozSekilleri = Array.from(document.querySelectorAll(".goz-sekil"));
  const lerp = (a, b, t) => a + (b - a) * t;

  // Fare hedefi (-1..1), anlık değer, kulak yayı ve göz durumu
  const hedef = { x: 0, y: 0 };
  const anlik = { x: 0, y: 0 };
  const kulak = { aci: 0, hiz: 0 };
  let gozKisma = 1;          // 1 = normal, .7 = düşünürken kısık
  let kirpmaBasi = -1;       // göz kırpmanın başladığı an
  let sonHareket = 0;
  let nabiz = 0;             // konuşurken her kelimede 1 olur, sonra söner

  /* --- İmleç takibi: sadece hedefi günceller, çizim beklemeDongusu'nda --- */
  function imlecTakibi(e) {
    hedef.x = Math.max(-1, Math.min(1, (e.clientX / window.innerWidth - 0.62) * 2.4));
    hedef.y = Math.max(-1, Math.min(1, (e.clientY / window.innerHeight - 0.42) * 2.2));
    sonHareket = performance.now();
  }

  /* --- Göz kırpma: 3-6 sn'de bir başlatır; asıl kırpma karede hesaplanır --- */
  function gozKirp() {
    kirpmaBasi = performance.now();
    if (!azalt.matches) setTimeout(gozKirp, 3000 + Math.random() * 3000);
  }

  // 0..1 arası kırpma oranı: 150 ms'de kapanıp açılır
  function kirpmaOrani(t) {
    if (kirpmaBasi < 0) return 1;
    const g = (t - kirpmaBasi) / 150;
    return g >= 1 ? 1 : 1 - 0.9 * Math.sin(Math.PI * g);
  }

  /* --- Katmanları kaydırarak "dönen kafa" hissi verir (sahte 3D) --- */
  function kafayiCiz(x, y, nefes) {
    parca.kafa.setAttribute("transform",
      `translate(${x * 10} ${y * 6 + nefes * 3 + nabiz * 3}) rotate(${x * 5 - nabiz * 1.2} 400 590)`);
    parca.kabuk.setAttribute("transform", `translate(${x * 4} ${y * 3})`);
    parca.yuz.setAttribute("transform", `translate(${x * 13} ${y * 9})`);
    parca.namlu.setAttribute("transform", `translate(${x * 20} ${y * 13})`);
    parca.gozler.setAttribute("transform", `translate(${x * 9} ${y * 7})`);
    parca.yansima.setAttribute("transform", `translate(${40 - x * 26} ${60 - y * 10})`);
    parca.golge.setAttribute("transform", `translate(${x * 14} 0)`);
    parca.govde.setAttribute("transform",
      `translate(${-x * 3} 0) translate(400 900) scale(1 ${1 + nefes * 0.008}) translate(-400 -900)`);
  }

  /* --- Kulaklar: kafanın dönüşüne gecikmeli, yaylı tepki --- */
  function kulakSalla(x, t) {
    const hedefAci = -x * 12 + Math.sin(t / 1300) * 1.2;
    kulak.hiz += (hedefAci - kulak.aci) * 0.06;   // yay
    kulak.hiz *= 0.86;                            // sönüm
    kulak.aci += kulak.hiz;
    parca.kulakSol.setAttribute("transform", `rotate(${kulak.aci} 252 232) translate(${-x * 3} 0)`);
    parca.kulakSag.setAttribute("transform", `rotate(${kulak.aci} 548 232) translate(${-x * 3} 0)`);
  }

  /* --- Gözler: kırpma ve kısılma için dikey ölçek --- */
  function gozleriCiz(t) {
    const s = kirpmaOrani(t) * gozKisma * (1 - nabiz * 0.08);
    gozSekilleri.forEach((g) => {
      const cx = g.dataset.cx, cy = g.dataset.cy;
      g.setAttribute("transform", `translate(${cx} ${cy}) scale(1 ${s}) translate(${-cx} ${-cy})`);
    });
  }

  /* --- Tek rAF döngüsü: takip, nefes, kulak, göz --- */
  function beklemeDongusu(t) {
    if (mobil.matches && t - sonHareket > 4000) {
      // Mobilde imleç yok: 4 sn'de bir yavaşça sağa-sola bakar
      hedef.x = Math.sin(t / 4000 * Math.PI) * 0.55;
      hedef.y = 0.1;
    }
    anlik.x = lerp(anlik.x, hedef.x, 0.08);
    anlik.y = lerp(anlik.y, hedef.y, 0.08);
    const nefes = Math.sin(t / 1600);
    nabiz *= 0.86;
    kafayiCiz(anlik.x, anlik.y, nefes);
    kulakSalla(anlik.x, t);
    gozleriCiz(t);
    requestAnimationFrame(beklemeDongusu);
  }

  /* --- Ses: dosya yok, Web Audio ile kısa tonlar --- */
  let sesAcik = false, sesBaglam = null;
  try { sesAcik = localStorage.getItem("patikaSes") === "1"; } catch (_) {}
  function sesCal(tur) {
    if (!sesAcik) return;
    try {
      sesBaglam = sesBaglam || new (window.AudioContext || window.webkitAudioContext)();
      const notalar = { tik: [[1200, 0, 0.03]], blip: [[660, 0, 0.08], [990, 0.09, 0.08]], bildirim: [[784, 0, 0.12], [1046, 0.13, 0.16]] }[tur];
      const t0 = sesBaglam.currentTime;
      notalar.forEach(([f, d, sure]) => {
        const o = sesBaglam.createOscillator(), g = sesBaglam.createGain();
        o.type = "sine"; o.frequency.value = f;
        g.gain.setValueAtTime(0.0001, t0 + d);
        g.gain.exponentialRampToValueAtTime(0.05, t0 + d + 0.01);
        g.gain.exponentialRampToValueAtTime(0.0001, t0 + d + sure);
        o.connect(g).connect(sesBaglam.destination); o.start(t0 + d); o.stop(t0 + d + sure + 0.02);
      });
    } catch (_) { /* ses desteklenmiyorsa sessiz devam */ }
  }
  /* --- Konuşma: tarayıcının Türkçe sesiyle okur (Web Speech API, ücretsiz) --- */
  const SELAM = "Merhaba, ben Patika. Dijital veteriner asistanınız. Size nasıl yardımcı olabilirim?";
  const konusmaVar = "speechSynthesis" in window;
  let turkceSes = null, konusmaNo = 0, yedekRitim = null, sessizSure = null;

  // Cihazdaki Türkçe sesi bulur (Mac: Yelda, Windows: Tolga vb.)
  function sesSec() {
    if (!konusmaVar) return;
    const sesler = speechSynthesis.getVoices().filter((v) => v.lang && v.lang.toLowerCase().startsWith("tr"));
    turkceSes = sesler.find((v) => v.localService) || sesler[0] || null;
  }
  if (konusmaVar) { sesSec(); speechSynthesis.onvoiceschanged = sesSec; }

  // Her kelimede: EKG zıplar, kafa hafifçe sallanır, gözler kısılır
  function kelimeVurgusu() {
    nabiz = 1;
    svg.classList.add("vurgu");
    setTimeout(() => svg.classList.remove("vurgu"), 110);
  }

  function konusmaBitti(no) {
    if (no !== konusmaNo) return;          // eski konuşmanın geç gelen olayı
    clearInterval(yedekRitim); clearTimeout(sessizSure);
    svg.classList.remove("konusuyor");
  }

  function konusmayiDurdur() {
    konusmaNo++;
    clearInterval(yedekRitim); clearTimeout(sessizSure);
    if (konusmaVar) speechSynthesis.cancel();
    svg.classList.remove("konusuyor");
  }

  // Metni okur; ses kapalıysa sadece EKG metnin uzunluğu kadar akar
  function konus(metin) {
    konusmayiDurdur();
    const no = konusmaNo;
    if (!metin) return;
    svg.classList.add("konusuyor");
    if (!sesAcik || !konusmaVar || azalt.matches) {
      sessizSure = setTimeout(() => konusmaBitti(no), Math.min(4000, 600 + metin.length * 40));
      return;
    }
    const soz = new SpeechSynthesisUtterance(metin);
    soz.lang = "tr-TR"; if (turkceSes) soz.voice = turkceSes;
    soz.rate = 1.02; soz.pitch = 1.2;          // biraz tiz: sevimli robot
    let kelimeGeldi = false;
    soz.onboundary = (e) => { if (!e.name || e.name === "word") { kelimeGeldi = true; kelimeVurgusu(); } };
    soz.onend = soz.onerror = () => konusmaBitti(no);
    // Bazı sesler kelime olayı göndermez: o zaman ritmi biz tutarız
    yedekRitim = setInterval(() => { if (!kelimeGeldi) kelimeVurgusu(); }, 190);
    speechSynthesis.speak(soz);
  }

  // İçerik HTML'inden okunacak cümleyi çıkarır (küçük notlar okunmaz)
  function okunacakMetin(html) {
    const d = document.createElement("div"); d.innerHTML = html;
    const baslik = d.querySelector(".ana-metin"); if (!baslik) return "";
    const not = baslik.querySelector("small"); if (not) not.remove();
    return baslik.textContent.trim();
  }

  function sesAyarla(acik, kullanici) {
    sesAcik = acik;
    el("ses-ac").setAttribute("aria-pressed", String(acik));
    el("ses-kapat").setAttribute("aria-pressed", String(!acik));
    try { localStorage.setItem("patikaSes", acik ? "1" : "0"); } catch (_) {}
    if (!acik) { konusmayiDurdur(); return; }
    sesCal("blip");
    if (kullanici) setTimeout(() => konus(SELAM), 250);   // tarayıcı ilk konuşmayı tıklamayla izin verir
  }

  /* --- Klinik bilgileri: Klinik tablosundan view model ile gelir, layout data- attribute'larına yazar --- */
  const sahneVeri = el("sahne").dataset;
  const KLINIK = {
    telefon: sahneVeri.telefon,
    telefonLink: sahneVeri.telefonLink,
    adres: sahneVeri.adres
  };
  const haritaLink = sahneVeri.harita;
  const girisYapti = sahneVeri.giris === "1";
  const uye = sahneVeri.uye === "1";      // randevuyu sadece Üye rolü alabilir (API de böyle)

  /* --- LED: aktif konuyu yakar (0 = hepsi sönük) --- */
  function ledYak(no) {
    document.querySelectorAll("#ledler circle").forEach((c, i) => {
      c.setAttribute("fill", i + 1 === no ? "#EDF882" : "#596064");
    });
  }

  /* --- İçerik değiştirme: bulanıklaş → Patika düşünür → yeni içerik netleşir --- */
  const icerik = el("icerik");
  const ilkIcerik = icerik.innerHTML;
  function icerikDegistir(html, konu) {
    const bekle = azalt.matches ? 0 : 300;
    konusmayiDurdur();
    icerik.classList.add("cikis");
    svg.classList.add("dusunuyor"); gozKisma = 0.7; ledYak(konu);
    setTimeout(() => {
      icerik.innerHTML = html;
      icerik.classList.remove("cikis"); icerik.classList.add("giris");
      void icerik.offsetWidth;
      icerik.classList.remove("giris");
      svg.classList.remove("dusunuyor"); gozKisma = 1;
      sesCal("bildirim");
      konus(okunacakMetin(html));
      haplariBagla();
    }, bekle + (azalt.matches ? 0 : 500));
  }

  /* =====================================================================
     YARDIMCILAR: API cevabını göstermeden önce kullanılan küçük fonksiyonlar
     ===================================================================== */
  const BASA_DON_HAPI = '<button class="hap" type="button" data-basa>Başa dön</button>';
  const ULASAMIYORUM = "Şu an bilgiye ulaşamıyorum, birazdan tekrar dener misin?";

  // API'den gelen metni (hayvan adı, hizmet adı...) HTML'e koymadan önce zararsız hale getirir.
  // Yoksa adı "<script>" olan bir hayvan sayfada kod çalıştırabilirdi (XSS).
  function kacis(metin) {
    return String(metin).replace(/[&<>"']/g, (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
  }

  // API beklerken: eski içerik bulanıklaşır, Patika düşünür (cevap gelince icerikDegistir devam eder)
  function dusunmeyeBasla(konu) {
    konusmayiDurdur();
    svg.classList.remove("acil");
    icerik.classList.add("cikis");
    svg.classList.add("dusunuyor"); gozKisma = 0.7; ledYak(konu);
  }

  // Hata cevabından kullanıcıya gösterilecek Türkçe mesaj. Servisin mesajı varsa ({ mesaj: "..." }) o kullanılır.
  function hataMesaji(xhr) {
    const cevap = xhr && xhr.responseJSON;
    if (cevap && cevap.mesaj) return cevap.mesaj;
    // Boş zorunlu alanda [ApiController] kendi biçimiyle döner: { errors: { Telefon: ["..."] } } → ilk mesajı al
    if (cevap && cevap.errors) {
      const ilk = Object.values(cevap.errors)[0];
      if (ilk && ilk.length) return ilk[0];
    }
    if (xhr && xhr.status === 400) return "Formda eksik bilgi var, lütfen kontrol eder misin?";
    return ULASAMIYORUM;
  }

  // API hata verdi: giriş yoksa (401) giriş iste, değilse nedenini söyle. Sayfa asla boş kalmaz.
  function apiHatasi(konu, xhr) {
    if (xhr && xhr.status === 401) { girisGerekli(konu); return; }
    icerikDegistir('<h2 class="ana-metin">' + kacis(hataMesaji(xhr)) + '</h2>' +
      '<div class="haplar">' + BASA_DON_HAPI + '</div>', konu);
  }

  // Kişisel konularda (randevu, aşı) giriş yapılmamışsa. Girişten sonra returnUrl ile bu sayfaya dönülür.
  function girisGerekli(konu) {
    icerikDegistir('<h2 class="ana-metin">Bunun için önce giriş yapmalısın.' +
      '<small>Giriş yaptıktan sonra seni buraya geri getiririm.</small></h2>' +
      '<div class="haplar"><a class="hap hap-koyu" href="/Hesap/Giris?returnUrl=%2FAsistan">Giriş yap</a>' +
      '<a class="hap" href="/Hesap/Kayit?returnUrl=%2FAsistan">Kayıt ol</a>' + BASA_DON_HAPI + '</div>', konu);
  }

  // Admin veya Veteriner giriş yaptıysa: randevu ve aşı bölümleri hayvan sahipleri için, personel panele yönlendirilir
  function personelCevabi(konu) {
    icerikDegistir('<h2 class="ana-metin">Bu bölüm hayvan sahipleri için. Randevuları panelden yönetebilirsin.</h2>' +
      '<div class="haplar"><a class="hap hap-koyu" href="/RandevuYonetim">Randevu Onayları</a>' + BASA_DON_HAPI + '</div>', konu);
  }

  // Kullanıcının hiç hayvanı yoksa (randevu ve aşı takvimi hayvansız olmaz)
  function hayvanYok(konu) {
    icerikDegistir('<h2 class="ana-metin">Henüz kayıtlı bir dostun yok. Önce onu tanıyalım.' +
      '<small>Hayvanlarım sayfasından birkaç bilgiyle ekleyebilirsin.</small></h2>' +
      '<div class="haplar"><a class="hap hap-koyu" href="/EvcilHayvan/Create">Dostumu ekle</a>' + BASA_DON_HAPI + '</div>', konu);
  }

  // "2026-12-12T00:00:00" → "12 Aralık"; başka bir yıldaysa yıl da yazılır → "15 Aralık 2027"
  // (yıl olmazsa gelecek yılın 15 Aralık'ı bugünün tarihiyle karışıyordu)
  function tarihYaz(tarih) {
    const t = new Date(tarih);
    const secenekler = { day: "numeric", month: "long" };
    if (t.getFullYear() !== new Date().getFullYear()) secenekler.year = "numeric";
    return t.toLocaleDateString("tr-TR", secenekler);
  }

  // Bugünden kaç gün sonra (geçmişse eksi). Saatleri sıfırlıyoruz ki yarım gün farkı yuvarlamayı bozmasın.
  function gunFarki(tarih) {
    const t = new Date(tarih); t.setHours(0, 0, 0, 0);
    const bugun = new Date(); bugun.setHours(0, 0, 0, 0);
    return Math.round((t - bugun) / 86400000);
  }

  // Tarih kutusu için yyyy-mm-dd (bugünden gunSonra gün sonrası, yerel saatle)
  function tarihKutusuDegeri(gunSonra) {
    const d = new Date(); d.setDate(d.getDate() + gunSonra);
    return d.getFullYear() + "-" + String(d.getMonth() + 1).padStart(2, "0") + "-" + String(d.getDate()).padStart(2, "0");
  }

  // 750 → "750 ₺", 750.5 → "750,50 ₺", 1250 → "1.250 ₺". Kuruşu varsa hep 2 hane, yoksa ",00" yazılmaz.
  function paraYaz(tutar) {
    const sayi = Number(tutar);
    const hane = Number.isInteger(sayi) ? 0 : 2;
    return sayi.toLocaleString("tr-TR", { minimumFractionDigits: hane, maximumFractionDigits: hane }) + " ₺";
  }

  /* =====================================================================
     HİZMETLERİMİZ: GET /api/hizmetler (herkese açık)
     ===================================================================== */
  function hizmetler() {
    dusunmeyeBasla(4);
    $.getJSON("/api/hizmetler")
      .done(function (liste) {
        if (liste.length === 0) {
          icerikDegistir('<h2 class="ana-metin">Şu an listelenecek bir hizmetimiz yok.</h2>' +
            '<div class="haplar">' + BASA_DON_HAPI + '</div>', 4);
          return;
        }
        // Her satır bir buton: tıklanınca randevu formu bu hizmet seçili açılır (data-hizmet)
        const satirlar = liste.map((h) =>
          '<li><button class="liste-satir" type="button" data-hizmet="' + h.id + '">' + kacis(h.ad) +
          '<span class="sag">' + h.sureDakika + ' dk · ' + paraYaz(h.ucret) + '</span></button></li>').join("");
        icerikDegistir('<h2 class="ana-metin">Şunlarda yardımcı olabilirim:' +
          '<small>Birine dokunursan o hizmet için randevu formunu açarım.</small></h2>' +
          '<ul class="liste">' + satirlar + '</ul><div class="haplar">' + BASA_DON_HAPI + '</div>', 4);
      })
      .fail((xhr) => apiHatasi(4, xhr));
  }

  /* =====================================================================
     AŞI TAKVİMİ: GET /api/hayvanlar → her hayvan için GET /api/hayvanlar/{id}/asilar
     ===================================================================== */
  function asiTakvimi() {
    if (!girisYapti) { girisGerekli(3); return; }
    if (!uye) { personelCevabi(3); return; }
    dusunmeyeBasla(3);
    $.getJSON("/api/hayvanlar")
      .done(function (hayvanlar) {
        if (hayvanlar.length === 0) { hayvanYok(3); return; }
        // Her hayvan için ayrı istek; Promise.all hepsi gelince devam eder, biri bile hata verirse catch çalışır
        const istekler = hayvanlar.map((h) => $.getJSON("/api/hayvanlar/" + h.id + "/asilar"));
        Promise.all(istekler)
          .then(asiCevabi)
          .catch((xhr) => apiHatasi(3, xhr));
      })
      .fail((xhr) => apiHatasi(3, xhr));
  }

  // Bütün hayvanların takviminden Patika'nın cümlesini ve listeyi kurar
  function asiCevabi(takvimler) {
    // Hepsinin bekleyen aşılarını tek listede topla, en yakın tarih başa gelsin
    const bekleyenler = [];
    takvimler.forEach((t) => t.yaklasan.forEach((a) => bekleyenler.push({ hayvan: t.hayvanAdi, asi: a })));
    bekleyenler.sort((x, y) => new Date(x.asi.tarih) - new Date(y.asi.tarih));

    icerikDegistir(asiCumlesi(bekleyenler[0]) + asiListesi(takvimler) +
      '<div class="haplar"><button class="hap hap-koyu" type="button" data-konu="1">Randevu oluştur</button>' +
      BASA_DON_HAPI + '</div>', 3);
  }

  // Ana cümle: en yakın (veya gecikmiş) aşı. Patika bunu sesli okur.
  function asiCumlesi(enYakin) {
    if (!enYakin) {
      return '<h2 class="ana-metin">Yaklaşan bir aşı görünmüyor, harika!' +
        '<small>Yeni aşı kayıtlarını muayenede hekimimiz ekler.</small></h2>';
    }
    const ad = kacis(enYakin.hayvan), asi = kacis(enYakin.asi.asiAdi);
    const gun = gunFarki(enYakin.asi.tarih);
    if (enYakin.asi.durum === "Gecikmis") {
      return '<h2 class="ana-metin">' + ad + ' için ' + asi + ' aşısı ' + (-gun) + ' gün gecikti.' +
        '<small>Hemen bir randevu ayarlayalım mı?</small></h2>';
    }
    const ne = gun === 0 ? "bugün" : gun + " gün kaldı";
    return '<h2 class="ana-metin">Sıradaki aşı: ' + ad + ', ' + asi + '. ' + tarihYaz(enYakin.asi.tarih) + ', ' + ne + '.</h2>';
  }

  // Her hayvan için en fazla 3 bekleyen aşı; gecikmiş olanın solunda mercan nokta
  function asiListesi(takvimler) {
    let html = "";
    takvimler.forEach((t) => {
      if (t.yaklasan.length === 0) return;
      html += '<li class="liste-baslik">' + kacis(t.hayvanAdi) + '</li>';
      t.yaklasan.slice(0, 3).forEach((a) => {
        const sinif = a.durum === "Gecikmis" ? "liste-satir gecikmis" : "liste-satir";
        html += '<li><div class="' + sinif + '">' + kacis(a.asiAdi) +
          '<span class="sag">' + tarihYaz(a.tarih) + '</span></div></li>';
      });
    });
    return html ? '<ul class="liste">' + html + '</ul>' : "";
  }

  /* =====================================================================
     RANDEVU OLUŞTUR: hayvan + hizmet → tarih → uygun saat → POST /api/randevular
     ===================================================================== */
  function randevuFormu(secilenHizmetId) {
    if (!girisYapti) { girisGerekli(1); return; }
    if (!uye) { personelCevabi(1); return; }
    dusunmeyeBasla(1);
    // İki listeyi aynı anda iste; ikisi de gelince formu kur
    Promise.all([$.getJSON("/api/hayvanlar"), $.getJSON("/api/hizmetler")])
      .then(function (sonuc) {
        const hayvanlar = sonuc[0], hizmetListesi = sonuc[1];
        if (hayvanlar.length === 0) { hayvanYok(1); return; }
        icerikDegistir(randevuFormuHtml(hayvanlar, hizmetListesi, secilenHizmetId), 1);
      })
      .catch((xhr) => apiHatasi(1, xhr));
  }

  // Formun HTML'i. Saatler form ekrana gelince saatleriGetir() ile ayrıca doldurulur.
  function randevuFormuHtml(hayvanlar, hizmetListesi, secilenHizmetId) {
    const hayvanSecenek = hayvanlar.map((h) =>
      '<option value="' + h.id + '">' + kacis(h.ad) + '</option>').join("");
    const hizmetSecenek = hizmetListesi.map((h) =>
      '<option value="' + h.id + '"' + (h.id === secilenHizmetId ? " selected" : "") + '>' +
      kacis(h.ad) + ' · ' + paraYaz(h.ucret) + '</option>').join("");
    return '<h2 class="ana-metin">Hemen bakalım. Kimin için randevu alıyoruz?</h2>' +
      '<form class="acil-form" id="randevu-form" novalidate>' +
        '<div><label class="etiket" for="r-hayvan">Dostun</label><select id="r-hayvan">' + hayvanSecenek + '</select></div>' +
        '<div><label class="etiket" for="r-hizmet">Hizmet</label><select id="r-hizmet">' + hizmetSecenek + '</select></div>' +
        '<div><label class="etiket" for="r-tarih">Tarih</label>' +
          '<input id="r-tarih" type="date" min="' + tarihKutusuDegeri(0) + '" value="' + tarihKutusuDegeri(1) + '"></div>' +
        '<fieldset><legend>Uygun saat</legend><div class="saatler-alan" id="r-saatler"></div></fieldset>' +
        '<p class="form-hata" id="r-hata" role="alert"></p>' +
        '<div class="haplar"><button class="hap hap-koyu" type="submit">Randevuyu gönder</button>' + BASA_DON_HAPI + '</div>' +
      '</form>';
  }

  // Seçilen gün + hizmet + hayvan için boş saatler: GET /api/veterinerler/uygun. Hekim başına bir satır saat hapı.
  function saatleriGetir() {
    const alan = el("r-saatler");
    if (!alan) return;
    const istek = { hizmetId: el("r-hizmet").value, tarih: el("r-tarih").value, evcilHayvanId: el("r-hayvan").value };
    alan.innerHTML = '<p class="bilgi-not">Saatlere bakıyorum…</p>';
    $.getJSON("/api/veterinerler/uygun", istek)
      .done(function (hekimler) {
        if (hekimler.length === 0) {
          alan.innerHTML = '<p class="bilgi-not">Bu gün için boş saat kalmadı, başka bir gün seçebilirsin.</p>';
          return;
        }
        // Radyo butonunun değeri "hekimId|saat": gönderirken ikisini de buradan okuyacağız
        alan.innerHTML = hekimler.map((h) =>
          '<div class="saat-grup"><span class="etiket">' + kacis(h.adSoyad) + '</span><div class="secenekler">' +
          h.saatler.map((s) => '<label><input type="radio" name="saat" value="' + h.veterinerId + '|' + s + '"><span>' + s + '</span></label>').join("") +
          '</div></div>').join("");
      })
      .fail((xhr) => { alan.innerHTML = '<p class="bilgi-not">' + kacis(hataMesaji(xhr)) + '</p>'; });
  }

  // Formu gönderir. Çakışma vb. varsa RandevuService'in Türkçe mesajı gelir; Patika onu okur.
  function randevuGonder(e) {
    e.preventDefault();
    const hata = el("r-hata");
    const secili = e.target.querySelector("input[name=saat]:checked");
    if (!secili) { hata.textContent = "Lütfen bir saat seç."; return; }
    const [veterinerId, saat] = secili.value.split("|");
    const veri = {
      evcilHayvanId: Number(el("r-hayvan").value), hizmetId: Number(el("r-hizmet").value),
      veterinerId: Number(veterinerId), baslangic: el("r-tarih").value + "T" + saat + ":00"
    };
    sesCal("blip");
    $.ajax({ url: "/api/randevular", type: "POST", contentType: "application/json", data: JSON.stringify(veri) })
      .done(randevuBasarili)
      .fail(function (xhr) {
        if (xhr.status === 401) { girisGerekli(1); return; }
        hata.textContent = hataMesaji(xhr);
        konus(hata.textContent);   // çakışma nedenini Patika sesli söyler
        saatleriGetir();           // o saat bu arada dolmuş olabilir: listeyi tazele
      });
  }

  // 201 Created: cevapta yeni randevunun DTO'su var
  function randevuBasarili(randevu) {
    const saat = new Date(randevu.baslangic).toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" });
    icerikDegistir('<h2 class="ana-metin">Tamamdır! Randevun onay bekliyor. 🐾' +
      '<small>' + kacis(randevu.hayvanAdi) + ' · ' + tarihYaz(randevu.baslangic) + ' ' + saat +
      '. Randevularım sayfasında Bekliyor olarak görebilirsin, hekim onaylayınca durumu değişir.</small></h2>' +
      '<div class="haplar"><a class="hap hap-koyu" href="/Randevu">Randevularım</a>' + BASA_DON_HAPI + '</div>', 1);
  }

  /* --- Acil Durum: numara, ara, kliniğe uyarı, yol tarifi --- */
  function acilDurum() {
    svg.classList.add("acil");
    icerikDegistir(
      '<h2 class="ana-metin">Acil bir durum varsa hemen arayın, 7/24 buradayız.</h2>' +
      '<a class="acil-numara" href="' + KLINIK.telefonLink + '">' + kacis(KLINIK.telefon) + '</a>' +
      '<p class="acil-not">Zehirlenme, nefes darlığı, kanama ya da bilinç kaybında beklemeyin. ' +
      'Arayamıyorsanız kliniğe uyarı gönderin, nöbetçi hekim sizi geri arasın.</p>' +
      '<div class="haplar">' +
        '<a class="hap hap-koyu" href="' + KLINIK.telefonLink + '">Hemen ara</a>' +
        '<button class="hap hap-acil" type="button" data-uyari>Kliniğe acil uyarı gönder</button>' +
        '<a class="hap" href="' + kacis(haritaLink) + '" target="_blank" rel="noopener">Yol tarifi</a>' +
        BASA_DON_HAPI +
      '</div>', 2);
  }

  // Kısa uyarı formu: durum + geri aranacak telefon + not
  function acilFormu() {
    const durumlar = ["Zehirlenme", "Nefes darlığı", "Kanama", "Kaza / yaralanma", "Diğer"];
    const secenek = durumlar.map((d, i) =>
      '<label><input type="radio" name="durum" value="' + d + '"' + (i === 0 ? " required" : "") + '><span>' + d + '</span></label>').join("");
    icerikDegistir(
      '<h2 class="ana-metin">Kliniğe acil uyarı gönderelim.<small>Nöbetçi hekim panelde hemen görür ve sizi geri arar.</small></h2>' +
      '<form class="acil-form" id="acil-form" novalidate>' +
        '<fieldset><legend>Ne oldu?</legend><div class="secenekler">' + secenek + '</div></fieldset>' +
        '<div><label class="etiket" for="acil-tel">Sizi arayacağımız numara</label>' +
          '<input id="acil-tel" name="telefon" type="tel" inputmode="tel" autocomplete="tel" placeholder="05xx xxx xx xx" required></div>' +
        '<div><label class="etiket" for="acil-not">Kısa not (isteğe bağlı)</label>' +
          '<input id="acil-not" name="not" type="text" maxlength="140" placeholder="Örn. Alex çikolata yedi, kusuyor"></div>' +
        '<p class="form-hata" id="acil-hata" role="alert"></p>' +
        '<div class="haplar"><button class="hap hap-acil" type="submit">Uyarıyı gönder</button>' +
        '<button class="hap" type="button" data-geri-acil>Vazgeç</button></div>' +
      '</form>', 2);
  }

  // Uyarıyı API'ye gönderir. Telefon biçimi ve "5 dakikada bir" kuralı sunucuda (AcilUyariService);
  // burada sadece durum seçilmiş mi diye bakıyoruz ki kullanıcı boşuna beklemesin.
  function acilGonder(e) {
    e.preventDefault();
    const f = e.target, hata = el("acil-hata");
    const durum = f.querySelector("input[name=durum]:checked");
    if (!durum) { hata.textContent = "Lütfen ne olduğunu seçin."; return; }
    hata.textContent = "";
    const veri = { durum: durum.value, telefon: f.telefon.value, not: f.not.value.trim() };
    const buton = f.querySelector("button[type=submit]");
    buton.disabled = true;   // panikte çift tıklanırsa iki istek gitmesin
    sesCal("blip");
    $.ajax({ url: "/api/acil-uyarilar", type: "POST", contentType: "application/json", data: JSON.stringify(veri) })
      .done(acilBasarili)                                    // 201: cevapta kaydedilen uyarı var
      .fail((xhr) => { buton.disabled = false; acilHata(xhr); });
  }

  // 400 (geçersiz telefon/durum) ve 429 (5 dk içinde tekrar) cevaplarında sunucunun mesajı gösterilir ve okunur.
  // Sunucuya hiç ulaşılamadıysa (status 0) kullanıcı mutlaka aramaya yönlendirilir.
  function acilHata(xhr) {
    const hata = el("acil-hata");
    const araHapi = el("acil-hemen-ara");
    if (xhr.status === 400 || xhr.status === 429) {
      hata.textContent = hataMesaji(xhr);
      if (araHapi) araHapi.remove();   // sunucuya ulaşıldı; önceki denemenin "Hemen ara" hapı kalmasın
    } else {
      hata.textContent = "Uyarı gönderilemedi, lütfen hemen arayın: " + KLINIK.telefon;
      // Mesajın hemen altına tek dokunuşla arayan hap (art arda denemede ikincisi eklenmez)
      if (!araHapi) hata.insertAdjacentHTML("afterend",
        '<div class="haplar" id="acil-hemen-ara"><a class="hap hap-koyu" href="' + KLINIK.telefonLink + '">Hemen ara</a></div>');
    }
    konus(hata.textContent);
  }

  function acilBasarili(veri) {
    icerikDegistir(
      '<h2 class="ana-metin">Uyarınız kliniğe iletildi. Nöbetçi hekim sizi birazdan arayacak.' +
      '<small>Durum: ' + kacis(veri.durum) + '. Beklemek istemezseniz hemen arayın.</small></h2>' +
      '<a class="acil-numara" href="' + KLINIK.telefonLink + '">' + kacis(KLINIK.telefon) + '</a>' +
      '<div class="haplar"><a class="hap hap-koyu" href="' + KLINIK.telefonLink + '">Hemen ara</a>' +
      '<a class="hap" href="' + kacis(haritaLink) + '" target="_blank" rel="noopener">Yol tarifi</a>' +
      BASA_DON_HAPI + '</div>', 2);
  }

  // Hap numarası → çalışacak fonksiyon (1 Randevu, 2 Acil, 3 Aşı, 4 Hizmetler; LED numarası da bu)
  const konular = { 1: () => randevuFormu(), 2: acilDurum, 3: asiTakvimi, 4: hizmetler };

  // İçerik her değiştiğinde yeni gelen butonlara olayları bağlar
  function haplariBagla() {
    icerik.querySelectorAll(".hap").forEach((h) => h.addEventListener("mouseenter", () => sesCal("tik")));
    icerik.querySelectorAll(".hap[data-konu]").forEach((h) => {
      h.addEventListener("click", () => { sesCal("blip"); konular[Number(h.dataset.konu)](); });
    });
    // Hizmetler listesindeki satır: randevu formunu o hizmet seçili açar
    icerik.querySelectorAll("[data-hizmet]").forEach((s) => {
      s.addEventListener("click", () => { sesCal("blip"); randevuFormu(Number(s.dataset.hizmet)); });
    });
    icerik.querySelectorAll("[data-basa]").forEach((b) => b.addEventListener("click", basaDon));
    const uyari = icerik.querySelector("[data-uyari]");
    if (uyari) uyari.addEventListener("click", () => { sesCal("blip"); acilFormu(); });
    const geri = icerik.querySelector("[data-geri-acil]");
    if (geri) geri.addEventListener("click", acilDurum);
    const kop = icerik.querySelector("#kopyala");
    if (kop) kop.addEventListener("click", epostaKopyala);
    formlariBagla();
  }

  // Ekranda form varsa gönderme ve değişiklik olaylarını bağlar
  function formlariBagla() {
    const acilForm = el("acil-form");
    if (acilForm) acilForm.addEventListener("submit", acilGonder);
    const randevuForm = el("randevu-form");
    if (!randevuForm) return;
    randevuForm.addEventListener("submit", randevuGonder);
    // Hayvan, hizmet veya tarih değişince boş saatler yeniden hesaplanır
    ["r-hayvan", "r-hizmet", "r-tarih"].forEach((id) => {
      el(id).addEventListener("change", () => { el("r-hata").textContent = ""; saatleriGetir(); });
    });
    saatleriGetir();
  }

  function basaDon() { svg.classList.remove("acil"); icerikDegistir(ilkIcerik, 0); }

  /* --- Hemen Ulaşın menüsü: aç/kapat, dışarı tıklayınca ve Esc ile kapanır --- */
  function ulasimMenusu(ac) {
    el("ulasim").classList.toggle("acik", ac);
    el("hemen-buton").setAttribute("aria-expanded", String(ac));
  }

  /* --- E-posta kopyala: ikon 1.5 sn ✓ olur --- */
  function epostaKopyala() {
    const b = this, eski = b.innerHTML;
    (navigator.clipboard ? navigator.clipboard.writeText("merhaba@patikavet.com") : Promise.reject()).catch(() => {});
    b.innerHTML = '<svg viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M3 8.5l3 3 7-7"/></svg>';
    setTimeout(() => { b.innerHTML = eski; }, 1500);
  }

  /* --- Giriş: karakter belirir, metinler sırayla bulanıktan nete gelir --- */
  function girisAnimasyonu() {
    const sahne = el("sahne");
    document.querySelectorAll(".sirali").forEach((s, i) => { s.style.transitionDelay = (0.25 + i * 0.12) + "s"; });
    requestAnimationFrame(() => requestAnimationFrame(() => sahne.classList.remove("giris-bekle")));
    setTimeout(() => {
      document.querySelectorAll(".sirali").forEach((s) => { s.style.transitionDelay = ""; });
      el("tanitim").classList.remove("bulanik");
    }, azalt.matches ? 0 : 2000);
    setTimeout(() => konus(SELAM), 900);   // ses kapalıysa veya izin yoksa sadece EKG akar
  }

  /* --- Başlat --- */
  sesAyarla(sesAcik);
  el("ses-ac").addEventListener("click", () => sesAyarla(true, true));
  el("ses-kapat").addEventListener("click", () => sesAyarla(false, true));
  el("basa-don").addEventListener("click", basaDon);
  el("hemen-buton").addEventListener("click", (e) => { e.stopPropagation(); ulasimMenusu(!el("ulasim").classList.contains("acik")); });
  document.addEventListener("click", (e) => { if (!e.target.closest("#ulasim")) ulasimMenusu(false); });
  document.addEventListener("keydown", (e) => { if (e.key === "Escape") ulasimMenusu(false); });
  el("menu-acil").addEventListener("click", () => { ulasimMenusu(false); acilDurum(); });
  haplariBagla();
  girisAnimasyonu();
  if (!azalt.matches) {
    window.addEventListener("pointermove", imlecTakibi, { passive: true });
    requestAnimationFrame(beklemeDongusu);
    setTimeout(gozKirp, 2500);
  } else {
    kafayiCiz(0, 0, 0);
  }
})();
