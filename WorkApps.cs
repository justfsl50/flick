using System;

static class WorkApps {
    public static void Register(Action<string,string> pack) {
        pack("Obsidian",
            "New note|Ctrl+N;Quick switcher|Ctrl+O;;;;;;Command palette|Ctrl+P;Find in note|Ctrl+F;");
        pack("ONENOTE",
            "New page|Ctrl+N;Open notebook|Ctrl+O;;Back|Alt+Left;Forward|Alt+Right;Previous page|Ctrl+PageUp;Next page|Ctrl+PageDown;;Find on page|Ctrl+F;Full-page view|F11");
        pack("Photoshop",
            "New image|Ctrl+N;;;;;Previous document|Ctrl+Shift+Tab;Next document|Ctrl+Tab;;Discover|Ctrl+F;");
        pack("Illustrator",
            "New document|Ctrl+N;Open document|Ctrl+O;Close document|Ctrl+W;;;Previous document|Ctrl+Shift+F6;Next document|Ctrl+F6;Keyboard shortcuts|Ctrl+Alt+Shift+K;;");
        pack("gimp-3",
            "New image|Ctrl+N;Open image|Ctrl+O;Close image|Ctrl+W;;;;;;;Fullscreen|F11");
        pack("Acrobat,AcroRd32",
            ";Open PDF|Ctrl+O;Close document|Ctrl+F4;Previous page|Ctrl+PageUp;Next page|Ctrl+PageDown;Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;;Find in PDF|Ctrl+F;Open navigation pane|Ctrl+Shift+F5");
        pack("SumatraPDF",
            "New window|Ctrl+N;Open document|Ctrl+O;Close document|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;Previous page|PageUp;Next page|PageDown;Command palette|Ctrl+K;Find text|Ctrl+F;Fullscreen|F11");
        pack("soffice.bin,soffice",
            "New document|Ctrl+N;Open document|Ctrl+O;;;;;;Templates|Ctrl+Shift+N;Find|Ctrl+F;");
        pack("Figma",
            "New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Actions menu|Ctrl+K;Find|Ctrl+F;Toggle UI|Ctrl+\\");
        pack("Linear",
            "New issue|Ctrl+N;Go to inbox|Ctrl+I;;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous item|Alt+Up;Next item|Alt+Down;Command menu|Ctrl+K;Search|Ctrl+F;Toggle sidebar|Ctrl+B");
    }
}
