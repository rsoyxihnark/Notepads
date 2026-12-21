namespace Notepads.Services
{
    using Microsoft.Toolkit.Uwp.Helpers;
    using System.Collections.Generic;

    public static class FileExtensionProvider
    {
        public static ISet<string> TextDocumentFileExtensions { get; } = new HashSet<string>()
        {
            ".txt", ".md", ".markdown"
        };

        public static ISet<string> AllSupportedFileExtensions { get; } = new HashSet<string>()
        {
            ".ass",
            ".asm",
            ".asp", ".aspx",
            ".ahk",
            ".bash", ".bash_aliases", ".bash_history", ".bash_login", ".bash_logout", ".bash_profile",
            ".bat", ".cmd",
            ".bib",
            ".bond",
            ".buildpath",
            ".c", ".m", ".i",
            ".cgi",
            ".cht",
            ".clj", ".cljs", ".cljc", ".cljx", ".clojure", ".edn",
            ".cmake",
            ".coffee", ".cson", ".iced",
            ".csv",
            ".cfg", ".config", ".cnf", ".conf", ".properties", ".directory",
            ".cpp", ".cc", ".mm", ".cxx", ".ii", ".ino",
            ".csproj",
            ".cs", ".csx", ".cake",
            ".css", ".scss",
            ".dat",
            ".patch", ".diff", ".rej",
            ".dockerfile",
            ".ebuild",
            ".env",
            ".fs", ".fsi", ".fsx", ".fsscript",
            ".gitignore", ".gitattributes", ".gitconfig",
            ".glslp",
            ".glsp",
            ".go",
            ".groovy", ".gvy", ".gradle",
            ".handlebars", ".hbs", ".hjs",
            ".h", ".hpp", ".hh", ".hxx",
            ".hlsl", ".hlsli", ".fx", ".fxh", ".vsh", ".psh", ".cginc", ".compute",
            ".html", ".htm", ".shtml", ".xhtml", ".mdoc", ".jshtm", ".volt",
            ".htaccess",
            ".ini",
            ".install",
            ".java", ".jav",
            ".js", ".jsx", ".es6", ".mjs", ".cjs", ".pac",
            ".json", ".hintrc", ".jsonc", ".jsonld", ".babelrc", ".eslintrc", ".jslintrc", ".bowerrc", ".jscsrc", ".webmanifest", ".har",
            ".jsp", ".jspx",
            ".less",
            ".lic",
            ".log",
            ".lrc",
            ".lua",
            ".m3u", ".m3u8",
            ".map",
            ".md", ".markdown", ".mkd", ".mdwn", ".mdown", ".markn", ".mdtxt",
            ".nfo",
            ".npmrc",
            ".opt",
            ".p6", ".pl6", ".pm6", ".nqp",
            ".pl", ".pm", ".psgi",
            ".php", ".php4", ".php5", ".phtml", ".ctp",
            ".pod", ".podspec",
            ".ps1", ".psm1", ".psd1", ".pssc", ".psrc",
            ".profile",
            ".project", ".prj",
            ".plist",
            ".jade", ".pug",
            ".pvd",
            ".py",
            ".cshtml",
            ".resx",
            ".r", ".rhistory", ".rprofile", ".rt",
            ".rb", ".rbx", ".rjs", ".gemspec", ".rake", ".ru", ".erb", ".rbi", ".arb",
            ".bashrc", ".vimrc", ".rc",
            ".rs",
            ".shader",
            ".sh",
            ".sql", ".dsql",
            ".ssa",
            ".srt",
            ".swift",
            ".txt",
            ".t",
            ".toml",
            ".ts", ".tsx",
            ".user",
            ".v",
            ".vb", ".vbs", ".brs", ".bas",
            ".vuerc",
            ".vue",
            ".xaml",
            ".xml", ".xsd", ".ascx", ".atom", ".axml", ".bpmn", ".cpt", ".csl",
            ".xsl",
            ".yml", ".yaml",
            ".zshrc",
            ".zsh_history",
        };

        public static bool IsFileExtensionSupported(string fileExtension)
        {
            if (SystemInformation.Instance.OperatingSystemVersion.Build >= 19041)
            {
                return true;
            }

            if (string.IsNullOrEmpty(fileExtension))
            {
                return false;
            }

            if (!fileExtension.StartsWith("."))
            {
                fileExtension = "." + fileExtension;
            }

            return AllSupportedFileExtensions.Contains(fileExtension.ToLower());
        }
    }
}