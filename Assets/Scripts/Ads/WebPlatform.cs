// Веб-майданчик, для якого збирається WebGL: від нього залежить рекламна мережа
public enum WebPlatform
{
    // itch.io — без реклами мережі
    Itch,
    // Facebook Instant Games — FBInstant (потрібен WebGL-шаблон Facebook)
    Facebook,
    // Свій сайт — Google AdSense for Games
    Site,
}
