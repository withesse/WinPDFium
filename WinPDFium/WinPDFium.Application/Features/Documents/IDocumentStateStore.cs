using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

public interface IDocumentStateStore
{
    Task<PdfDocumentStateMetadata?> LoadMetadataAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    Task<PersistedDocumentState?> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    void Save(string filePath, PersistedDocumentState state);
}
