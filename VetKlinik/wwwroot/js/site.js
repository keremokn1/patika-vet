// Sitenin genel jQuery kodları: formlar ve (ileride) API çağrıları.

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
});
