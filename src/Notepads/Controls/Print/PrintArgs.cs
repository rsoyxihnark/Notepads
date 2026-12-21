namespace Notepads.Controls.Print
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Windows.ApplicationModel.Core;
    using Windows.ApplicationModel.Resources;
    using Windows.Graphics.Printing;
    using Windows.Graphics.Printing.OptionDetails;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Printing;
    using Windows.UI.Xaml.Media;
    using Services;
    using TextEditor;

    public static class PrintArgs
    {
        private static string _headerText = string.Empty;

        private static string _footerText = string.Empty;

        private static double _applicationContentMarginLeft = 0.075;

        private static double _applicationContentMarginTop = 0.03;

        private static PrintDocument _printDocument;

        private static IPrintDocumentSource _printDocumentSource;

        private static List<UIElement> _printPreviewPages;

        private static List<FrameworkElement> _firstPage;

        private static Page _sourcePage;

        private static Canvas PrintCanvas => _sourcePage.FindName("PrintCanvas") as Canvas;

        private static readonly ResourceLoader _resourceLoader = ResourceLoader.GetForCurrentView();

        public static void PreparePrintContent(ITextEditor[] textEditors)
        {
            _printPreviewPages.Clear();

            _firstPage.Clear();

            PrintCanvas.Children.Clear();

            foreach (var textEditor in textEditors)
            {
                var textDocument = textEditor.GetText();
                if (!string.IsNullOrEmpty(textDocument))
                {
                    var page = new PrintPageFormat(textDocument,
                        new FontFamily(AppSettingsService.EditorFontFamily),
                        AppSettingsService.EditorFontSize,
                        _headerText,
                        _footerText);

                    _firstPage.Add(page);

                    PrintCanvas.Children.Add(page);
                    PrintCanvas.InvalidateMeasure();
                    PrintCanvas.UpdateLayout();
                }
            }
        }

        public static void RegisterForPrinting(Page sourcePage)
        {
            _sourcePage = sourcePage;
            _printPreviewPages = new List<UIElement>();
            _firstPage = new List<FrameworkElement>();

            _printDocument = new PrintDocument();
            _printDocumentSource = _printDocument.DocumentSource;
            _printDocument.Paginate += CreatePrintPreviewPages;
            _printDocument.GetPreviewPage += GetPrintPreviewPage;
            _printDocument.AddPages += AddPrintPages;

            PrintManager printMan = PrintManager.GetForCurrentView();
            printMan.PrintTaskRequested += PrintTaskRequested;
        }

        public static void UnregisterForPrinting()
        {
            if (_printDocument == null)
            {
                return;
            }

            _printDocument.Paginate -= CreatePrintPreviewPages;
            _printDocument.GetPreviewPage -= GetPrintPreviewPage;
            _printDocument.AddPages -= AddPrintPages;

            PrintManager printMan = PrintManager.GetForCurrentView();
            printMan.PrintTaskRequested -= PrintTaskRequested;

            PrintCanvas.Children.Clear();
        }

        private static void CreatePrintPreviewPages(object sender, PaginateEventArgs e)
        {
            lock (_printPreviewPages)
            {
                _printPreviewPages.Clear();

                PrintCanvas.Children.Clear();

                RichTextBlockOverflow lastRTBOOnPage;

                PrintTaskOptions printingOptions = e.PrintTaskOptions;

                PrintPageDescription pageDescription = printingOptions.GetPageDescription(0);

                var count = 0;
                do
                {
                    lastRTBOOnPage = AddOnePrintPreviewPage(null, pageDescription, count);

                    while (lastRTBOOnPage.HasOverflowContent && lastRTBOOnPage.Visibility == Visibility.Visible)
                    {
                        lastRTBOOnPage = AddOnePrintPreviewPage(lastRTBOOnPage, pageDescription, count);
                    }

                    count += 1;
                } while (count < _firstPage.Count);

                PrintDocument printDoc = (PrintDocument)sender;

                printDoc.SetPreviewPageCount(_printPreviewPages.Count, PreviewPageCountType.Intermediate);
            }
        }

        private static RichTextBlockOverflow AddOnePrintPreviewPage(RichTextBlockOverflow lastRTBOAdded, PrintPageDescription printPageDescription, int count)
        {
            FrameworkElement page;

            RichTextBlockOverflow textLink;

            if (lastRTBOAdded == null)
            {
                page = _firstPage[count];

                StackPanel header = (StackPanel)page.FindName("Header");
                if (!string.IsNullOrEmpty(_headerText))
                {
                    header.Visibility = Visibility.Visible;
                    TextBlock headerTextBlock = (TextBlock)page.FindName("HeaderTextBlock");
                    headerTextBlock.Text = _headerText;
                }
                else
                {
                    header.Visibility = Visibility.Collapsed;
                }

                StackPanel footer = (StackPanel)page.FindName("Footer");
                if (!string.IsNullOrEmpty(_footerText))
                {
                    footer.Visibility = Visibility.Visible;
                    TextBlock footerTextBlock = (TextBlock)page.FindName("FooterTextBlock");
                    footerTextBlock.Text = _footerText;
                }
                else
                {
                    footer.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                page = new ContinuationPageFormat(lastRTBOAdded,
                    new FontFamily(AppSettingsService.EditorFontFamily),
                    AppSettingsService.EditorFontSize,
                    _headerText,
                    _footerText);
            }

            page.Width = printPageDescription.PageSize.Width;
            page.Height = printPageDescription.PageSize.Height;

            Grid printableArea = (Grid)page.FindName("PrintableArea");

            double marginWidth = Math.Max(printPageDescription.PageSize.Width - printPageDescription.ImageableRect.Width, printPageDescription.PageSize.Width * _applicationContentMarginLeft * 2);
            double marginHeight = Math.Max(printPageDescription.PageSize.Height - printPageDescription.ImageableRect.Height, printPageDescription.PageSize.Height * _applicationContentMarginTop * 2);

            printableArea.Width = _firstPage[count].Width - marginWidth;
            printableArea.Height = _firstPage[count].Height - marginHeight;

            PrintCanvas.Children.Add(page);
            PrintCanvas.InvalidateMeasure();
            PrintCanvas.UpdateLayout();

            textLink = (RichTextBlockOverflow)page.FindName("ContinuationPageLinkedContainer");

            if (!textLink.HasOverflowContent && textLink.Visibility == Visibility.Visible)
            {
                PrintCanvas.UpdateLayout();
            }

            _printPreviewPages.Add(page);

            return textLink;
        }

        private static void GetPrintPreviewPage(object sender, GetPreviewPageEventArgs e)
        {
            PrintDocument printDoc = (PrintDocument)sender;
            printDoc.SetPreviewPage(e.PageNumber, _printPreviewPages[e.PageNumber - 1]);
        }

        private static void AddPrintPages(object sender, AddPagesEventArgs e)
        {
            for (int i = 0; i < _printPreviewPages.Count; i++)
            {
                _printDocument.AddPage(_printPreviewPages[i]);
            }

            PrintDocument printDoc = (PrintDocument)sender;

            printDoc.AddPagesComplete();
        }

        private static void PrintTaskRequested(PrintManager sender, PrintTaskRequestedEventArgs e)
        {
            PrintTask printTask = null;
            printTask = e.Request.CreatePrintTask("Notepads", sourceRequestedArgs =>
            {
                var deferral = sourceRequestedArgs.GetDeferral();
                PrintTaskOptionDetails printDetailedOptions = PrintTaskOptionDetails.GetFromPrintTaskOptions(printTask.Options);
                IList<string> displayedOptions = printTask.Options.DisplayedOptions;

                displayedOptions.Clear();
                displayedOptions.Add(StandardPrintTaskOptions.Orientation);
                displayedOptions.Add(StandardPrintTaskOptions.Copies);
                displayedOptions.Add(StandardPrintTaskOptions.MediaSize);
                displayedOptions.Add(StandardPrintTaskOptions.InputBin);

                PrintCustomTextOptionDetails leftMargin = printDetailedOptions.CreateTextOption("LeftMargin", _resourceLoader.GetString("Print_LeftMarginEntry_Title"));
                PrintCustomTextOptionDetails topMargin = printDetailedOptions.CreateTextOption("TopMargin", _resourceLoader.GetString("Print_TopMarginEntry_Title"));
                leftMargin.Description = topMargin.Description = _resourceLoader.GetString("Print_MarginEntry_Description");
                leftMargin.TrySetValue(Math.Round(100 * _applicationContentMarginLeft, 1).ToString());
                topMargin.TrySetValue(Math.Round(100 * _applicationContentMarginTop, 1).ToString());
                displayedOptions.Add("LeftMargin");
                displayedOptions.Add("TopMargin");

                PrintCustomTextOptionDetails headerText = printDetailedOptions.CreateTextOption("HeaderText", _resourceLoader.GetString("Print_HeaderEntry_Title"));
                PrintCustomTextOptionDetails footerText = printDetailedOptions.CreateTextOption("FooterText", _resourceLoader.GetString("Print_FooterEntry_Title"));
                headerText.TrySetValue(_headerText);
                footerText.TrySetValue(_footerText);
                displayedOptions.Add("HeaderText");
                displayedOptions.Add("FooterText");

                displayedOptions.Add(StandardPrintTaskOptions.CustomPageRanges);
                displayedOptions.Add(StandardPrintTaskOptions.Duplex);
                displayedOptions.Add(StandardPrintTaskOptions.Collation);
                displayedOptions.Add(StandardPrintTaskOptions.MediaType);
                displayedOptions.Add(StandardPrintTaskOptions.Bordering);
                displayedOptions.Add(StandardPrintTaskOptions.PrintQuality);
                displayedOptions.Add(StandardPrintTaskOptions.HolePunch);
                displayedOptions.Add(StandardPrintTaskOptions.Staple);

                printTask.Options.MediaSize = PrintMediaSize.Default;

                printDetailedOptions.OptionChanged += PrintDetailedOptions_OptionChanged;

                printTask.Completed += async (s, args) =>
                {
                    if (args.Completion == PrintTaskCompletion.Failed)
                    {
                        await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal, () =>
                        {
                            NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("Print_NotificationMsg_PrintFailed"), 1500);
                        });
                    }
                };

                sourceRequestedArgs.SetSource(_printDocumentSource);

                deferral.Complete();
            });
        }

        private static async void PrintDetailedOptions_OptionChanged(PrintTaskOptionDetails sender, PrintTaskOptionChangedEventArgs args)
        {
            bool invalidatePreview = false;

            string optionId = args.OptionId as string;
            if (string.IsNullOrEmpty(optionId))
            {
                return;
            }

            if (optionId == "HeaderText")
            {
                PrintCustomTextOptionDetails headerText = (PrintCustomTextOptionDetails)sender.Options["HeaderText"];
                _headerText = headerText.Value.ToString();
                invalidatePreview = true;
            }

            if (optionId == "FooterText")
            {
                PrintCustomTextOptionDetails footerText = (PrintCustomTextOptionDetails)sender.Options["FooterText"];
                _footerText = footerText.Value.ToString();
                invalidatePreview = true;
            }

            if (optionId == "LeftMargin")
            {
                PrintCustomTextOptionDetails leftMargin = (PrintCustomTextOptionDetails)sender.Options["LeftMargin"];
                var leftMarginValueConverterArg = double.TryParse(leftMargin.Value.ToString(), out var leftMarginValue);
                if (leftMarginValue > 50 || leftMarginValue < 0 || !leftMarginValueConverterArg)
                {
                    leftMargin.ErrorText = _resourceLoader.GetString("Print_ErrorMsg_ValueOutOfRange");
                    return;
                }
                else if (Math.Round(leftMarginValue, 1) != leftMarginValue)
                {
                    leftMargin.ErrorText = _resourceLoader.GetString("Print_ErrorMsg_DecimalOutOfRange");
                    return;
                }
                leftMargin.ErrorText = string.Empty;
                _applicationContentMarginLeft = (Math.Round(leftMarginValue / 100, 3));
                invalidatePreview = true;
            }

            if (optionId == "TopMargin")
            {
                PrintCustomTextOptionDetails topMargin = (PrintCustomTextOptionDetails)sender.Options["TopMargin"];
                var topMarginValueConverterArg = double.TryParse(topMargin.Value.ToString(), out var topMarginValue);
                if (topMarginValue > 50 || topMarginValue < 0 || !topMarginValueConverterArg)
                {
                    topMargin.ErrorText = _resourceLoader.GetString("Print_ErrorMsg_ValueOutOfRange");
                    return;
                }
                else if (Math.Round(topMarginValue, 1) != topMarginValue)
                {
                    topMargin.ErrorText = _resourceLoader.GetString("Print_ErrorMsg_DecimalOutOfRange");
                    return;
                }
                topMargin.ErrorText = string.Empty;
                _applicationContentMarginTop = (Math.Round(topMarginValue / 100, 3));
                invalidatePreview = true;
            }

            if (invalidatePreview)
            {
                await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal, () =>
                {
                    _printDocument.InvalidatePreview();
                });
            }
        }

        public static async Task ShowPrintUIAsync()
        {
            try
            {
                await PrintManager.ShowPrintUIAsync();
            }
            catch (Exception e)
            {
                NotificationCenter.Instance.PostNotification(
                    _resourceLoader.GetString("Print_NotificationMsg_PrintError") + " " + e.Message + ", hr=" + e.HResult, 1500);
            }
        }
    }
}
