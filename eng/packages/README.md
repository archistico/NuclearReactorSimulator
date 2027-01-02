# Pacchetti locali

`IndustrialControls.Avalonia.1.2.0-nrs.f836050.nupkg` è la libreria grafica del simulatore, compilata dal commit `f836050` di
[IndustrialControls](https://github.com/archistico/IndustrialControls) senza modifiche al codice. Rispetto al pacchetto ufficiale mancano solo documenti e immagini.
`nuget.config` la prende da questa cartella e prende tutto il resto da nuget.org, così la compilazione è uguale in locale e su GitHub.

Per aggiornarla: `dotnet pack` da un commit preciso, un nuovo suffisso di versione con quel commit, e la versione corrispondente in `Directory.Packages.props`.
