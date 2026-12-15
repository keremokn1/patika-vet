// Bu dosya sitedeki bütün hareketleri (GSAP + ScrollTrigger + Lenis) tek yerde toplar.
// Her efekt ayrı bir fonksiyondur; ilgili element sayfada yoksa fonksiyon sessizce çıkar. En altta baslat() hepsini çağırır.

// Ortak hareket dili: bütün animasyonlar aynı yumuşaklık ve sürelerle çalışsın ki site tutarlı hissettirsin
const YUMUSAKLIK = "power3.out";
const SURE = 0.8;

// Lenis: tekerlekle kaydırmayı yumuşatır. ScrollTrigger'a her kaydırmada haber veririz ki animasyonlar doğru yerde tetiklensin.
// Ekran mobile küçülürse Lenis'i kapatabilmek için bir "temizle" fonksiyonu döndürür.
function yumusakKaydirma() {
    const lenis = new Lenis();
    lenis.on("scroll", ScrollTrigger.update);

    // GSAP'in kendi saati (ticker) Lenis'i de çalıştırsın: iki ayrı döngü olmasın
    function tik(zaman) {
        lenis.raf(zaman * 1000);   // ticker saniye verir, Lenis milisaniye ister
    }
    gsap.ticker.add(tik);

    return function () {
        gsap.ticker.remove(tik);
        lenis.destroy();
    };
}

// Başlıklar ekrana girince alttan yukarı kayarak belirir. Bir kez çalışır (once: true).
function baslikReveal() {
    const basliklar = document.querySelectorAll(".serif-baslik, .sayfa-basligi h1");
    basliklar.forEach(function (baslik) {
        gsap.from(baslik, {
            y: 40,
            opacity: 0,
            duration: SURE,
            ease: YUMUSAKLIK,
            scrollTrigger: { trigger: baslik, start: "top 85%", once: true }
        });
    });
}

// data-reveal="yukari" verilen bir kutunun içindeki elemanlar sırayla (stagger) aşağıdan gelir.
// Örn. hizmet kartları, "Ne beklemelisiniz" adımları, hekim kartları.
function siraliGiris() {
    const gruplar = document.querySelectorAll("[data-reveal='yukari']");
    gruplar.forEach(function (grup) {
        gsap.from(grup.children, {
            y: 60,
            opacity: 0,
            duration: SURE,
            ease: YUMUSAKLIK,
            stagger: 0.12,   // her eleman bir öncekinden 0.12 sn sonra başlar
            scrollTrigger: { trigger: grup, start: "top 80%", once: true }
        });
    });
}

// data-reveal="gorsel": fotoğraf alttan yukarı doğru "perde açılır" gibi görünür (clip-path).
function gorselReveal() {
    const gorseller = document.querySelectorAll("[data-reveal='gorsel']");
    gorseller.forEach(function (gorsel) {
        gsap.from(gorsel, {
            clipPath: "inset(100% 0% 0% 0%)",   // tamamen gizli → tamamen görünür (inset 0)
            duration: 1.2,
            ease: YUMUSAKLIK,
            scrollTrigger: { trigger: gorsel, start: "top 85%", once: true }
        });
    });
}

// Hero: kullanıcı aşağı kaydırdıkça köpek fotoğrafı hafifçe büyür, dev daire döner.
// scrub: true → animasyon zamana değil kaydırma miktarına bağlıdır; geri kaydırınca geri oynar.
function heroAnimasyonu() {
    const hero = document.querySelector(".hero");
    if (!hero) return;

    const zamanCizelgesi = gsap.timeline({
        scrollTrigger: { trigger: hero, start: "top top", end: "bottom top", scrub: true }
    });
    zamanCizelgesi.to(".hero-foto", { scale: 1.12, ease: "none" }, 0);
    zamanCizelgesi.to(".hero-daire", { rotation: 90, ease: "none" }, 0);
    zamanCizelgesi.to(".hero-icerik", { y: -80, ease: "none" }, 0);
}

// "Ne beklemelisiniz" bölümündeki köpek çizimi, kaydırdıkça kalemle çiziliyormuş gibi ortaya çıkar.
// Yöntem: her çizginin kesik uzunluğu çizginin boyu kadar yapılır (görünmez), sonra kaydırdıkça bu boşluk sıfıra iner.
function kopekCizimi() {
    const cizim = document.querySelector(".cizim-kopek");
    if (!cizim) return;

    const cizgiler = cizim.querySelectorAll("path");
    cizgiler.forEach(function (cizgi) {
        const uzunluk = cizgi.getTotalLength();
        gsap.set(cizgi, { strokeDasharray: uzunluk, strokeDashoffset: uzunluk });
    });
    gsap.to(cizgiler, {
        strokeDashoffset: 0,
        ease: "none",
        scrollTrigger: { trigger: cizim, start: "top 85%", end: "bottom 40%", scrub: true }
    });
}

// Hizmet tanıtım kartları: fare kartın neresindeyse kart o yöne hafifçe eğilir (3D tilt, en fazla ±8 derece).
function kartEgimi() {
    const kartlar = document.querySelectorAll(".tanitim-kart");
    kartlar.forEach(function (kart) {
        kart.addEventListener("mousemove", function (olay) {
            const kutu = kart.getBoundingClientRect();
            // Farenin kart içindeki yeri: sol kenar -0.5, sağ kenar +0.5
            const x = (olay.clientX - kutu.left) / kutu.width - 0.5;
            const y = (olay.clientY - kutu.top) / kutu.height - 0.5;
            gsap.to(kart, { rotationY: x * 16, rotationX: -y * 16, transformPerspective: 800, duration: 0.4 });
        });
        kart.addEventListener("mouseleave", function () {
            gsap.to(kart, { rotationY: 0, rotationX: 0, duration: 0.4 });
        });
    });
}

// İç sayfalardaki tablolar: satırlar yukarıdan aşağı sırayla belirir. Hafif ve kısa tutuldu ki tablo geç görünmesin.
function tabloSatirlari() {
    const satirlar = document.querySelectorAll(".tablo-koyu tbody tr");
    if (satirlar.length === 0) return;

    gsap.from(satirlar, { y: 12, opacity: 0, duration: 0.4, ease: YUMUSAKLIK, stagger: 0.04 });
}

// Hepsini başlatır. gsap.matchMedia ekran koşuluna göre efektleri açar/kapatır:
// - "Hareketi azalt" ayarı açık olan kullanıcıda hiçbir efekt çalışmaz, içerik direkt görünür.
// - Mobilde (992px altı) Lenis ve kart eğimi kapalı; sadece basit belirme efektleri çalışır.
function baslat() {
    if (typeof gsap === "undefined") return;   // kütüphane yüklenmediyse site animasyonsuz çalışmaya devam etsin
    gsap.registerPlugin(ScrollTrigger);

    const mm = gsap.matchMedia();
    mm.add({
        hareketli: "(prefers-reduced-motion: no-preference)",
        masaustu: "(min-width: 992px)"
    }, function (baglam) {
        if (!baglam.conditions.hareketli) return;

        baslikReveal();
        siraliGiris();
        gorselReveal();
        tabloSatirlari();
        heroAnimasyonu();
        kopekCizimi();

        if (baglam.conditions.masaustu) {
            kartEgimi();
            // matchMedia, koşul değişince (ör. pencere daraldı) burada döndürdüğümüz fonksiyonu çağırıp Lenis'i kapatır
            return yumusakKaydirma();
        }
    });
}

baslat();
