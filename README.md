# Kompania — Legion na Androidzie

Port lokalnego projektu Legion na Android 13+ (.NET 8, MonoGame 3.8.1).
Projekt korzysta bezpośrednio z katalogu `amiga-dotnet-legion-main`; nie usuwać go
ani nie zastępować inną rewizją bez ponownego zastosowania opisanych zmian.
Kod gry pozostaje w większości oryginalny. Android jest osobnym hostem, nie
przepisaniem gry w Javie/Kotlinie ani aplikacją WebView.

**Status:** działający szkielet portu z uruchamianą grą i lokalnym APK, nie
wydanie produkcyjne. .NET 8 i .NET 8 Android są już poza okresem wsparcia;
przed publikacją zaplanuj aktualizację do wspieranego .NET/Android i zgodnej
wersji MonoGame. Android 13 to minimalny system (API 33), a kompilacja korzysta
z API 34. Nie zakładaj, że target API 34 spełnia aktualne wymagania sklepów.

## Struktura

```text
Kompania.sln
global.json                         # SDK 8.0.428, latestPatch
src/
  Kompania.Core/                    # gra, typy, AMOS, IO i SharpMod jako wspólna biblioteka
    Input/                          # viewport i rozpoznawanie gestów
    Runtime/                        # synchronizacja wątku gry z renderowaniem
  Kompania.Android/                  # Activity, MonoGame, renderowanie, audio, dotyk
  Kompania.Content/                  # paczka danych + punkt wejścia MGCB
tests/Kompania.Core.Tests/          # testy Core i integracji z danymi
amiga-dotnet-legion-main/           # lokalny kod i oryginalne zasoby, wymagane do budowania
build.gradle.kts, gradlew*          # most Android Studio -> dotnet
.vscode/                            # zadania VS Code
```

W `Kompania.Core.csproj` pliki `.cs` z `AmigaNet.Types`, `AmigaNet.IO`,
`AmigaNet.Amos`, `AmigaNet.Legion` i `SharpMod.Core` są linkowane bez kopiowania.
Katalog źródłowy jest dołączony do repozytorium i musi być dostępny podczas
budowania, również w CI. Sam zestaw nowych projektów nie wystarczy do
budowania na innym komputerze.

## Wymagania

1. SDK .NET **8.0.428** i workload `android` dla tego SDK:

   ```powershell
   dotnet --version
   dotnet workload install android
   ```

   `global.json` wybiera SDK 8.0.428 lub nowszy patch z tej samej gałęzi;
   zainstalowanie tylko SDK 9/10 nie wystarcza. W tym środowisku osobna kopia
   znajduje się w `%USERPROFILE%\.dotnet\kompania-sdk-8`. Na bieżącą sesję:

   ```powershell
   $env:PATH = "$env:USERPROFILE\.dotnet\kompania-sdk-8;$env:PATH"
   dotnet --version
   ```

2. Android SDK Platform 34, Build Tools i Platform Tools (`adb`), JDK 17 oraz
   emulator API 33+ lub urządzenie Android 13+ z OpenGL ES 2.0. W razie
   problemów wskaż ścieżki bez zmiany profilu systemowego:

   ```powershell
   $env:ANDROID_HOME = "C:\Program Files (x86)\Android\android-sdk"
   $env:JAVA_HOME = "C:\Program Files\Microsoft\jdk-17.0.21.21-hotspot"
   ```

   Ścieżki są przykładami z tego komputera. Starszy workload może zgłaszać
   `XA0033` dla nietypowego formatu numeru tej wersji JDK mimo poprawnej
   kompilacji; użyj zgodnego JDK 17, jeżeli wystąpią błędy Javy.
3. Pełny lokalny katalog źródłowy i zasoby `amiga-dotnet-legion-main`. Odzyskanie
   pakietów NuGet wymaga dostępu do skonfigurowanego źródła pakietów.

## Budowanie, instalacja i podpis

W katalogu głównym, po ustawieniu SDK 8 w `PATH`:

```powershell
dotnet test .\tests\Kompania.Core.Tests\Kompania.Core.Tests.csproj
dotnet build .\Kompania.sln -c Debug
dotnet publish .\src\Kompania.Android\Kompania.Android.csproj -c Release
```

Domyślny RID to `android-arm64` (fizyczne urządzenia ARM64). Wyniki:

```text
src\Kompania.Android\bin\Debug\net8.0-android34.0\android-arm64\pl.kompania.legion-Signed.apk
src\Kompania.Android\bin\Release\net8.0-android34.0\android-arm64\publish\pl.kompania.legion-Signed.apk
```

Bez własnej konfiguracji `Signed.apk` jest podpisany lokalnym kluczem
debugowym: nadaje się do lokalnej instalacji, **nie do dystrybucji**.
Przy wydaniu produkcyjnym skonfiguruj bezpiecznie własny klucz i hasła
MSBuild (`AndroidKeyStore`, `AndroidSigningKeyStore`, `AndroidSigningKeyAlias`,
`AndroidSigningKeyPass`, `AndroidSigningStorePass`), nigdy w repozytorium.
Nie podmieniaj klucza po publikacji, bo aktualizacja aplikacji wymaga tego
samego podpisu.

Dla emulatora x86_64 i konkretnego urządzenia:

```powershell
dotnet build .\src\Kompania.Android\Kompania.Android.csproj -c Debug -p:RuntimeIdentifier=android-x64
adb devices
adb -s emulator-5554 install -r .\src\Kompania.Android\bin\Debug\net8.0-android34.0\android-x64\pl.kompania.legion-Signed.apk
adb -s emulator-5554 shell am start -n pl.kompania.legion/pl.kompania.legion.MainActivity
```

Jeśli wykrywanie SDK/JDK nie działa, do `dotnet build`/`publish` dodaj np.
`-p:AndroidSdkDirectory="C:\Program Files (x86)\Android\android-sdk"`
i `-p:JavaSdkDirectory="C:\Program Files\Microsoft\jdk-17.0.21.21-hotspot"`.
Nie podmieniaj APK ARM64 wariantem x64 na fizycznym telefonie.

## VS Code i Android Studio

- **VS Code:** otwórz katalog główny; zalecane rozszerzenia to C# i C# Dev Kit.
  Zadania obejmują build, publish, test oraz instalację wariantu x64. `dotnet`,
  Android SDK i JDK muszą być widoczne w środowisku procesu VS Code. Zadania
  umożliwiają budowanie; debugowanie C# na Androidzie wymaga zgodnego
  debuggera .NET/Android i konfiguracji środowiska.
- **Android Studio:** otwórz katalog główny jako projekt Gradle. Wrapper
  weryfikuje sumę dystrybucji; Gradle uruchamia zadania `buildApk`,
  `publishApk`, `installApk` i `testCore`, które delegują pracę do `dotnet`.
  Skopiuj `local.properties.example` do ignorowanego `local.properties` i
  ustaw `dotnet.path`, `sdk.dir`, `java.home` dla swojej maszyny. Wybierz
  np. `buildApk -PandroidRid=android-x64` lub
  `installApk -PandroidRid=android-x64 -PadbSerial=emulator-5554`.
  Most **nie** zamienia projektu w natywny projekt Gradle Android: Android
  Studio nie zapewnia natywnej obsługi kompilacji/debugowania C# tym mostem.
  Do edycji i debugowania zarządzanego kodu użyj VS Code z właściwymi
  narzędziami .NET. Zwykła konfiguracja Run Android Studio nie zastępuje
  zadania `installApk`.

## Sterowanie

- Stuknięcie i puszczenie: pojedynczy lewy klik.
- Przytrzymanie przez 500 ms: prawy klik i trzymanie prawego przycisku do
  puszczenia. Żaden lewy klik nie jest wysyłany przed rozpoznaniem gestu.
- Przeciągnięcie jednym palcem ponad 12 dp: przytrzymany prawy przycisk,
  używany przez oryginalny `SKROL` do przesuwania mapy. Ruch poza obszar
  obrazu przerywa gest.
- Dwa palce: pinch skaluje cały widok 1–3× wokół środka gestu, bez kliknięcia;
  przy powiększeniu dostępna jest tylko widoczna część obrazu. Przesunięcie
  środka dwóch palców pozwala przesunąć powiększony widok. Jest to lupa
  ekranu, nie zmiana modelu kamery gry. Dwupalcowe stuknięcie nie jest
  prawym klikiem.
- Przycisk `ABC`: pole tekstowe Androida; po wpisaniu zatwierdź `Done`.
  Nie działa jako pełna klawiatura z przytrzymanymi klawiszami, strzałkami
  i F1–F10. Do zatwierdzenia pustej nazwy można też użyć długiego dotyku.

Obraz logiczny 640×520 jest skalowany z zachowaniem proporcji; obszary poza
nim nie przyjmują dotyku. Próg ruchu jest liczony w dp, nie w pikselach.
Domyślna orientacja jest pozioma; język polski wybierany jest dla locale `pl`,
w pozostałych przypadkach zasoby `en`. Nie wszystkie teksty źródłowej gry są
przetłumaczone.

## Migracja źródła

| Moduł źródłowy | Sposób przeniesienia |
|---|---|
| `AmigaNet.Types`, `AmigaNet.IO`, `SharpMod.Core` | Kompilowane ze źródeł jako Core; dekodery IFF, fontów, banków i MOD pozostają bez konwersji. |
| `AmigaNet.Legion`, pathfinding, logika miast/bitew | Kompilowane ze źródeł bez zmiany reguł; konstruktor przyjmuje opcjonalny katalog zapisów, domyślnie zachowując `archiwum` dla desktopu. |
| `AmigaNet.Amos` | Interfejs hosta rozszerzony o domyślnie wyłączony tryb animacji klatkowych. Android wykonuje AMAL w klatce przy zaparkowanej logice; desktop nadal używa wątków. |
| `AmigaNet.Legion.DesktopApp` | Nie jest zależnością Androida: kod DesktopGL, SDL, mysz/klawiaturę, ścieżki i pętlę zastępują `MainActivity`, `KompaniaGame`, `LegionRenderer`, `TrackerAudio`. Projekt desktopowy pozostaje na .NET 6. |
| `original/legion` i `data/pl`, `data/en` | Pakowane jako `game-data.zip`; przy uruchomieniu rozpakowywane do prywatnego katalogu aplikacji, z kontrolą kluczowych plików. Prywatne `saves` pozostają niezależne od aktualizacji zasobów. Brak uprawnień do pamięci zewnętrznej. |

`Kompania.Content/Content.mgcb` to gotowy punkt wejścia dla **nowych** zasobów
MonoGame, obecnie bez pozycji. Oryginalne zasoby nie są przekształcane do XNB:
czytniki potrzebują oryginalnych indeksów palety i formatów AMOS. Przy dodaniu
nowych zasobów dodaj zgodną wersję `MonoGame.Content.Builder.Task` i wpisy
MGCB oraz ponownie sprawdź build; obecnie pipeline XNB nie jest uruchamiany.

Pakiety NuGet:

| Pakiet | Wersja | Zastosowanie |
|---|---:|---|
| `MonoGame.Framework.Android` | `3.8.1.303` | host Android, grafika, dotyk i audio |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | uruchamianie testów |
| `xunit` | `2.9.3` | testy |
| `xunit.runner.visualstudio` | `2.8.2` | adapter testów |

Weryfikacja (2026-12-09): `dotnet build` ARM64, `dotnet publish` Release
ARM64, most Gradle, oryginalny build desktop oraz testy Core przeszły. Na
emulatorze Android 16/API 36 x86_64 sprawdzono start, menu, klawiaturę,
uruchomienie mapy, przeciąganie i powrót z tła. Nie potwierdzono na fizycznym
ARM64 pełnego przebiegu gry, bitwy, audio, pinch, zapisu/odczytu przez UI,
rotacji ani tabletu; zapis/odczyt danych i gesty są objęte testami Core.
Przed wydaniem wykonaj te scenariusze na telefonie i tablecie, sprawdź pauzę
w pętlach gry, wydajność i kompletność zasobów. Kod źródłowy zgłasza istniejące
ostrzeżenia nullability.

## Prawa do kodu i zasobów

Lokalne źródło zawiera licencję GPL-3.0 w `amiga-dotnet-legion-main/LICENSE`.
Przed rozpowszechnianiem sprawdź obowiązki tej licencji oraz odrębne prawa do
oryginalnych zasobów gry; obecność zasobów w katalogu nie jest sama w sobie
potwierdzeniem uprawnień do ich dalszej dystrybucji.
