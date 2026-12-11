namespace LabelStudio.Application.Abstractions
{
    public interface IBarcodeImageFactory
    {
        byte[] CreateQrCodePng(string data, int width, int height, int margin);
        byte[] CreateBarcodePng(string data, string formatName, int width, int height, bool showText, int margin);
    }
}
