// jQuery Validation, ondalık ayırıcı olarak nokta bekler.
// Uygulama Türkçe (tr-TR) çalıştığı için sunucu "750,50" biçimini kabul eder;
// istemci tarafı doğrulama da virgüllü sayıları kabul edecek şekilde düzenlenir.
(function ($) {
    if (!$ || !$.validator) {
        return;
    }

    // jQuery Validation'ın kendi (İngilizce) varsayılan mesajlarının Türkçesi.
    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        email: "Geçerli bir e-posta adresi giriniz.",
        url: "Geçerli bir adres (URL) giriniz.",
        date: "Geçerli bir tarih giriniz.",
        number: "Geçerli bir sayı giriniz.",
        digits: "Yalnızca rakam giriniz.",
        equalTo: "Aynı değeri tekrar giriniz.",
        maxlength: $.validator.format("En fazla {0} karakter giriniz."),
        minlength: $.validator.format("En az {0} karakter giriniz."),
        rangelength: $.validator.format("{0} ile {1} karakter arasında bir değer giriniz."),
        range: $.validator.format("{0} ile {1} arasında bir değer giriniz."),
        max: $.validator.format("{0} veya daha küçük bir değer giriniz."),
        min: $.validator.format("{0} veya daha büyük bir değer giriniz."),
        step: $.validator.format("{0} sayısının katı olan bir değer giriniz.")
    });

    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(/\./g, "").replace(",", "."));
    }

    // Kabul edilenler: 750 | 750,5 | 1.250,75 (binlik ayırıcı nokta, ondalık virgül)
    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?(\d{1,3}(\.\d{3})+|\d+)(,\d+)?$/.test(deger);
    };

    $.validator.methods.range = function (deger, eleman, sinirlar) {
        var sayi = sayiyaCevir(deger);
        return this.optional(eleman) || (sayi >= sinirlar[0] && sayi <= sinirlar[1]);
    };

    // Tarih/saat alanlarında min ve max "2026-12-04" gibi ISO metnidir; bunlar metin olarak karşılaştırılır
    // (ISO biçiminde metin sırası = tarih sırası). Diğer alanlar sayı olarak karşılaştırılır.
    function tarihSaatAlaniMi(eleman) {
        return /^(date|time|datetime-local|month|week)$/.test(eleman.type);
    }

    $.validator.methods.min = function (deger, eleman, sinir) {
        if (this.optional(eleman)) return true;
        return tarihSaatAlaniMi(eleman) ? deger >= String(sinir) : sayiyaCevir(deger) >= sinir;
    };

    $.validator.methods.max = function (deger, eleman, sinir) {
        if (this.optional(eleman)) return true;
        return tarihSaatAlaniMi(eleman) ? deger <= String(sinir) : sayiyaCevir(deger) <= sinir;
    };
})(window.jQuery);
