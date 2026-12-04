namespace VeterinerKlinigi.Services;

/// <summary>Başarılı/başarısız sonucu ve hata mesajını taşıyan basit tip.</summary>
public record IslemSonucu(bool Basarili, string? HataMesaji)
{
    public static IslemSonucu Tamam() => new(true, null);
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}

/// <summary>Başarılıysa oluşan/değişen kaydı da taşıyan sonuç tipi.</summary>
public record IslemSonucu<T>(bool Basarili, string? HataMesaji, T? Deger)
{
    public static IslemSonucu<T> Tamam(T deger) => new(true, null, deger);
    public static IslemSonucu<T> Hata(string mesaj) => new(false, mesaj, default);
}
