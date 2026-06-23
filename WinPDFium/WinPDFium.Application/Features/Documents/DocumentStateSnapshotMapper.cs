namespace WinPDFium;

public static class DocumentStateSnapshotMapper
{
    public static PersistedDocumentState CreatePersistedDocumentState(DocumentStateSnapshot snapshot)
    {
        var state = new PersistedDocumentState
        {
            PageIndex = snapshot.PageIndex,
            Zoom = snapshot.Zoom,
            RotationDegrees = snapshot.RotationDegrees,
            HorizontalOffset = snapshot.HorizontalOffset,
            VerticalOffset = snapshot.VerticalOffset
        };

        foreach (DocumentStateBookmark bookmark in snapshot.Bookmarks)
        {
            state.Bookmarks.Add(new PersistedBookmark
            {
                Title = bookmark.Title,
                PageIndex = bookmark.PageIndex,
                Level = bookmark.Level
            });
        }

        return state;
    }
}
