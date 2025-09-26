using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using iTextSharp.text;
using iTextSharp.text.pdf;
using ZXing;
using ZXing.QrCode;
using Rectangle = iTextSharp.text.Rectangle;
using Font = iTextSharp.text.Font;

namespace ArtGallery.Windows.User
{
    public class PdfTicketService
    {
        public void GenerateTicketPdf(TicketViewModel ticket)
        {
            try
            {
                if (ArtGallery.Data.Application.CurrentUser == null)
                {
                    MessageBox.Show("User not authorized", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var user = ArtGallery.Data.Application.CurrentUser;

                Debug.WriteLine($"Generating PDF for: {user.FirstName} {user.LastName}");
                Debug.WriteLine($"Email: {user.Email}");

                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = $"Ticket_{ticket.ExhibitionName}_{DateTime.Now:yyyyMMddHHmmss}.pdf",
                    Filter = "PDF files (*.pdf)|*.pdf",
                    DefaultExt = ".pdf"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var stream = new FileStream(saveFileDialog.FileName, FileMode.Create))
                    {
                        Document document = new Document(PageSize.A4, 40, 40, 40, 40);
                        PdfWriter writer = PdfWriter.GetInstance(document, stream);

                        document.Open();

                        // Add header
                        AddHeader(document);

                        // Add ticket info
                        AddTicketInfo(document, ticket);

                        // Add visitor info - SIMPLIFIED WITHOUT CYRILLIC
                        AddVisitorInfo(document, ticket, user);

                        // Add QR code
                        AddQrCodeWithBorder(document, ticket.TicketCode);

                        // Add terms
                        AddTermsAndConditions(document);

                        document.Close();
                    }

                    MessageBox.Show($"Ticket saved: {saveFileDialog.FileName}", "Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"PDF creation error: {ex}");
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddHeader(Document document)
        {
            try
            {
                // Title only - no logo
                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18, BaseColor.DARK_GRAY);
                var title = new Paragraph("ART GALLERY - EXHIBITION TICKET", titleFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 20f
                };
                document.Add(title);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Header error: {ex.Message}");
            }
        }

        private void AddTicketInfo(Document document, TicketViewModel ticket)
        {
            try
            {
                // Section title
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.BLACK);
                var sectionTitle = new Paragraph("TICKET INFORMATION", sectionFont)
                {
                    SpacingAfter = 10f
                };
                document.Add(sectionTitle);

                // Create table
                PdfPTable table = new PdfPTable(2)
                {
                    WidthPercentage = 100,
                    SpacingAfter = 20f
                };
                table.SetWidths(new float[] { 40, 60 });

                AddTableRow(table, "Exhibition:", ticket.ExhibitionName, true);
                AddTableRow(table, "Date:", ticket.Date);
                AddTableRow(table, "Venue:", ticket.Venue ?? "Not specified");
                AddTableRow(table, "Type:", ticket.TicketType);
                AddTableRow(table, "Price:", $"{ticket.Price:N0} RUB");

                document.Add(table);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ticket info error: {ex.Message}");
            }
        }

        private void AddVisitorInfo(Document document, TicketViewModel ticket, ArtGallery.Data.Models.User user)
        {
            try
            {
                // Section title
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.BLACK);
                var sectionTitle = new Paragraph("VISITOR INFORMATION", sectionFont)
                {
                    SpacingAfter = 10f
                };
                document.Add(sectionTitle);

                // Get user data
                string visitorName = $"{user.LastName ?? ""} {user.FirstName ?? ""}".Trim();
                string email = user.Email ?? "Not specified";
                string purchaseDate = ticket.PurchaseDate.ToString("yyyy-MM-dd HH:mm");

                Debug.WriteLine($"PDF Data - Name: '{visitorName}', Email: '{email}', Date: '{purchaseDate}'");

                // Create table
                PdfPTable table = new PdfPTable(2)
                {
                    WidthPercentage = 100,
                    SpacingAfter = 20f
                };
                table.SetWidths(new float[] { 40, 60 });

                AddTableRow(table, "Visitor:", visitorName, true);
                AddTableRow(table, "Email:", email);
                AddTableRow(table, "Purchase Date:", purchaseDate);

                document.Add(table);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Visitor info error: {ex.Message}");

                // Add debug info
                var debugInfo = new Paragraph($"User: {user?.FirstName} {user?.LastName}",
                    FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.RED));
                document.Add(debugInfo);
            }
        }

        private void AddTableRow(PdfPTable table, string label, string value, bool boldValue = false)
        {
            try
            {
                // Label
                var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.DARK_GRAY);
                var labelCell = new PdfPCell(new Phrase(label, labelFont))
                {
                    Border = Rectangle.NO_BORDER,
                    Padding = 6,
                    BackgroundColor = new BaseColor(240, 240, 240),
                    HorizontalAlignment = Element.ALIGN_LEFT
                };

                // Value
                string displayValue = !string.IsNullOrEmpty(value) ? value : "Not specified";

                Font valueFont = boldValue ?
                    FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.BLACK) :
                    FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK);

                var valueCell = new PdfPCell(new Phrase(displayValue, valueFont))
                {
                    Border = Rectangle.NO_BORDER,
                    Padding = 6,
                    HorizontalAlignment = Element.ALIGN_LEFT
                };

                table.AddCell(labelCell);
                table.AddCell(valueCell);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Table row error: {ex.Message}");
            }
        }

        private void AddQrCodeWithBorder(Document document, string code)
        {
            try
            {
                // Section title
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.BLACK);
                var sectionTitle = new Paragraph("TICKET QR CODE", sectionFont)
                {
                    SpacingAfter = 10f,
                    Alignment = Element.ALIGN_CENTER
                };
                document.Add(sectionTitle);

                // Create QR code
                var qrCodeImage = GenerateQrCodeImage(code, 150, 150);
                if (qrCodeImage != null)
                {
                    qrCodeImage.Alignment = Element.ALIGN_CENTER;

                    // Container for QR code
                    var qrTable = new PdfPTable(1)
                    {
                        WidthPercentage = 40,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        SpacingBefore = 10f,
                        SpacingAfter = 15f
                    };

                    // Cell with border
                    var qrCell = new PdfPCell(qrCodeImage)
                    {
                        Border = Rectangle.BOX,
                        BorderColor = BaseColor.LIGHT_GRAY,
                        BorderWidth = 1f,
                        Padding = 10,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        VerticalAlignment = Element.ALIGN_MIDDLE
                    };

                    qrTable.AddCell(qrCell);
                    document.Add(qrTable);

                    // Text below QR code
                    var qrText = new Paragraph($"Ticket Code: {code}",
                        FontFactory.GetFont(FontFactory.HELVETICA, 9, BaseColor.DARK_GRAY))
                    {
                        Alignment = Element.ALIGN_CENTER,
                        SpacingAfter = 15f
                    };
                    document.Add(qrText);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"QR code error: {ex.Message}");
            }
        }

        private iTextSharp.text.Image GenerateQrCodeImage(string text, int width, int height)
        {
            try
            {
                var barcodeWriter = new BarcodeWriterPixelData
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new QrCodeEncodingOptions
                    {
                        Height = height,
                        Width = width,
                        Margin = 1,
                        ErrorCorrection = ZXing.QrCode.Internal.ErrorCorrectionLevel.M
                    }
                };

                var pixelData = barcodeWriter.Write(text);

                using (var bitmap = new Bitmap(pixelData.Width, pixelData.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
                {
                    var bitmapData = bitmap.LockBits(
                        new System.Drawing.Rectangle(0, 0, pixelData.Width, pixelData.Height),
                        System.Drawing.Imaging.ImageLockMode.WriteOnly,
                        System.Drawing.Imaging.PixelFormat.Format32bppRgb);

                    try
                    {
                        System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);
                    }
                    finally
                    {
                        bitmap.UnlockBits(bitmapData);
                    }

                    using (var memoryStream = new MemoryStream())
                    {
                        bitmap.Save(memoryStream, System.Drawing.Imaging.ImageFormat.Png);
                        return iTextSharp.text.Image.GetInstance(memoryStream.ToArray());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"QR generation error: {ex.Message}");
                return null;
            }
        }

        private void AddTermsAndConditions(Document document)
        {
            try
            {
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.BLACK);
                var sectionTitle = new Paragraph("TERMS AND CONDITIONS", sectionFont)
                {
                    SpacingBefore = 15f,
                    SpacingAfter = 5f
                };
                document.Add(sectionTitle);

                var terms = new Paragraph(
                    "• Present this ticket at the entrance\n" +
                    "• Ticket is valid only for specified dates\n" +
                    "• No refunds or exchanges\n" +
                    "• Personal ticket, non-transferable\n" +
                    "• Keep ticket until the end of exhibition",
                    FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.GRAY))
                {
                    Alignment = Element.ALIGN_LEFT,
                    SpacingAfter = 10f
                };
                document.Add(terms);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Terms error: {ex.Message}");
            }
        }
    }
}