# ING QuickCode

Intern Windows-prototype til BIMTypeCode 2022 DK. Skemaet indeholder 24 syntetiske rækker. Ændringer ligger i hukommelsen, indtil vinduet lukkes. Demoen kan ikke åbne eller ændre Revit-filer.

## Prøv skemaet

Åbn `ING-QuickCode.exe` på Windows x64. Revit og en separat .NET-installation er ikke nødvendige i denne udgave.

1. Søg efter `VRU` i visningen Alle. Der vises tre størrelser med fire objekter i hver.
2. Markér de tre celler i BIMTypeID med Shift + klik. Skriv `573003`, og tryk Enter. Kontrollér kode `573`, nummer `003` og 12 ændrede objekter.
3. Skriv `573301 Lyddæmper, VI` i én BIMTypeName. Kontrollér at BIMTypeID-Description følger navnet. BIMTypeCode-Description viser automatisk Kanal tilbehør.
4. Fortryd med Ctrl + Z. Prøv også at indsætte en kolonne fra Excel med Ctrl + V.
5. Ryd søgningen, afkryds BIMTypeCode og derefter Category under Gruppér efter, tryk Anvend, og fold en gruppe sammen. Hvid og #E8E8E8 skifter ved nyt ID. Grøn viser lokale ændringer, gul viser manglende ID.

## Genveje og gruppering

- Enter under indtastning og Ctrl + Enter udfylder markerede celler i samme kolonne.
- Klik på en udfyldt, redigerbar celle, og træk firkanten nederst til højre nedad. Slip på sidste række for at kopiere værdien. Esc annullerer, og Ctrl + Z fortryder hele kopieringen. Skjulte rækker springes over.
- Søg i Gruppér efter, vælg felterne i den ønskede rækkefølge, eller træk i grebene ved de valgte felter. Vælg Anvend for at opdatere skemaet. Ryd alle og Anvend viser en flad liste.
- Parameterlisten afspejler demoens datafelter. Antal er en optælling og indgår ikke som parameter.

## Prototype 3

- I Kolonner kan du finde, vise og skjule felter. Træk i kolonneoverskrifterne for at flytte dem, eller højreklik for at skjule. Kolonner, rækkefølge og bredder gemmes ved lukning i `%LOCALAPPDATA%/ING QuickCode/columns.json`.
- Klik på en kolonneoverskrift for stigende, faldende og derefter standardsortering inden for hver gruppe. Hold Shift nede for flere sorteringsfelter.
- Klik på status i bunden for at filtrere. Antallene gælder søgningen. En ændret række kan også mangle et ID eller have en ukendt kode.
- Den låste klassebeskrivelse kommer fra de 330 trecifrede værdier i kolonne B og C i arket BIMTypeCode2022DK fra BIMTypeCode - Værdiliste - 2022DK.xlsx. Den indlejrede tabel findes i `src/QuickCode.Core/BIMTypeCode2022DK.tsv`. Prøv 999001 i BIMTypeID for at se en lyserød beskrivelsescelle og en ukendt kode.
- Level, Type Mark og System Classification er syntetiske eksempler.

Koder kontrolleres for format. Redigering i gruppeoverskrifter, forhåndsvisning og integration med Revit er endnu ikke med. GUID-kontrollen i Core arbejder på parameteroplysninger og ændrer ingen bindinger.

## Udvikling

Brug .NET 8 SDK fra projektets rod. WPF kræver Windows for at køre. På Linux kan du bygge med Windows-targeting og køre kernens tests.

```sh
dotnet build QuickCode.sln -c Release
dotnet test QuickCode.sln -c Release --no-build
dotnet run --project src/QuickCode.Desktop
```

Byg en selvstændig Windows-pakke med følgende kommando.

```sh
dotnet publish src/QuickCode.Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None
```

Udgiv `ING-QuickCode.exe` fra `src/QuickCode.Desktop/bin/Release/net8.0-windows/win-x64/publish`. Demoen er ikke et Revit-addin.

## Prototype 4

Pile i kolonneoverskrifter viser retningen. Ved flere sorteringsfelter viser tallene prioriteten. Grebet med seks prikker flytter valgte felter i både Gruppér efter og Kolonner.

Titlen bruger [Inter Bold 4.1](https://github.com/rsms/inter/releases/tag/v4.1). Skrifttypen og [SIL Open Font License](src/QuickCode.Desktop/Fonts/LICENSE.txt) er indlejret i programmet.
