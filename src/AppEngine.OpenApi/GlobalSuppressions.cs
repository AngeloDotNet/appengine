using System.Diagnostics.CodeAnalysis;

// AV0029: la chiamata a services.AddOpenApi per versione è ridondante rispetto ad AddApiVersioning().AddOpenApi(), ma serve ad applicare le
// personalizzazioni: senza, le app che pubblicano il documento con MapOpenApi senza WithDocumentPerVersion riceverebbero 404.
// La soppressione è sull'assembly perché l'avviso compare anche nel file generato dal source generator OpenAPI, dove #pragma non arriva.
[assembly: SuppressMessage("Usage", "AV0029", Justification = "Redundant but required to apply the document customizations.")]
