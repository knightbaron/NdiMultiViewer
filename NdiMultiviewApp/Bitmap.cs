using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Media.Media3D;


namespace NdiMultiviewApp
{
    public class BitmapClass
    {
        #region ラベル用
        private StringFormat textFormat = new StringFormat()
        {   Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        private FontFamily fontFamily = new FontFamily("Arial");
        private Pen fontPen = new Pen(Color.Black, 2.0f);
        private float fontSize = 96.0f;
        private Brush LabelForeGround = new SolidBrush(Color.White);
        private Brush LabelBackGround = new SolidBrush(Color.FromArgb(128, Color.Black));

        private int LabelWidth = 960;
        private int LabelHeight = 100;
        private int MvWidth = 960;
        private int MvHeight = 540;
        #endregion

        #region 未受信
        private float NotRecvFontSize = 88.0f;
        private Brush NotRecvForeGround = new SolidBrush(Color.Black);
        #endregion

        #region 空のビットマップ

        public Bitmap EMPTY_BIT = new Bitmap(1920, 1080);

        /// <summary>
        /// 初期化（白色EMPTY_BITを生成するためだけ）
        /// </summary>
        public void Init()
        {
            
            EMPTY_BIT = new Bitmap(1920, 1080);
            
            // 新しいグラフィックを作成する
            Graphics graphics = Graphics.FromImage(EMPTY_BIT);

            graphics.FillRectangle(new SolidBrush(Color.White), 0, 0, 1920, 1080);

            DrawNoneName(graphics, new Point(1920 / 2, 1080/2 + 50));

            graphics.Dispose();
        }

        #endregion

        #region Bitbap生成

        public bool WritableBitToBitmap(WriteableBitmap writebit , out Bitmap Bitmap)
        {
            Bitmap = null;
            try
            {
                if (writebit == null) { return false; }

                // 処理
                var bitmap = new System.Drawing.Bitmap(
                    writebit.PixelWidth,
                    writebit.PixelHeight,
                    System.Drawing.Imaging.PixelFormat.Format32bppPArgb
                );
                var bitmapData = bitmap.LockBits(
                    new System.Drawing.Rectangle(System.Drawing.Point.Empty, bitmap.Size),
                    System.Drawing.Imaging.ImageLockMode.WriteOnly,
                    System.Drawing.Imaging.PixelFormat.Format32bppPArgb
                );
                writebit.CopyPixels(
                    System.Windows.Int32Rect.Empty,
                    bitmapData.Scan0,
                    bitmapData.Height * bitmapData.Stride,
                    bitmapData.Stride
                );
                bitmap.UnlockBits(bitmapData);

                Bitmap = bitmap;             
                return true;
            }
            catch (Exception e)
            {
                Debug.Print("WritableBitToBitmap Exception\n{0}",e.ToString());
                return false;
            }
        }

        #endregion

        #region マルチビュー生成

        public bool MultiView(Bitmap[] src , out Bitmap dst)
        {
            dst = null;
            try
            {
                //Stopwatch sw = new Stopwatch();
                //sw.Start();
                //上部
                Bitmap up = ImageCombineH(new Bitmap[] { src[0],src[1] });

                //下部
                Bitmap down = ImageCombineH(new Bitmap[] { src[2], src[3] });

                //結合
                Bitmap bmp = ImageCombineV(new Bitmap[] { up, down });

                //リサイズ
                dst = ResizeBitmap(bmp, 1920, 1080);

                //Debug.Print("MultiView : {0}", sw.ElapsedMilliseconds);
                return true;
            }
            catch(Exception e)
            {
                Debug.Print("MultiView Exeption\n{0}", e.ToString());
                return false;
            }
        }

        /// <summary>
        /// 画像を横に結合する
        /// </summary>
        /// <param name="src">結合するBitmapの配列</param>
        /// <returns>結合されたBitmapオブジェクト</returns>
        private Bitmap ImageCombineH(Bitmap[] src)
        {
            // 結合後のサイズを計算
            int dstWidth = 0, dstHeight = 0;
            System.Drawing.Imaging.PixelFormat dstPixelFormat = System.Drawing.Imaging.PixelFormat.Format8bppIndexed;

            for (int i = 0; i < src.Length; i++)
            {

                if (dstHeight < src[i].Height) dstHeight = src[i].Height;
                dstWidth += src[i].Width;

                // 最大のビット数を検索
                if (Bitmap.GetPixelFormatSize(dstPixelFormat)
                    < Bitmap.GetPixelFormatSize(src[i].PixelFormat))
                {
                    dstPixelFormat = src[i].PixelFormat;
                }
            }

            var dst = new Bitmap(dstWidth, dstHeight, dstPixelFormat);
            var dstRect = new Rectangle();

            using (var g = Graphics.FromImage(dst))
            {
                for (int i = 0; i < src.Length; i++)
                {
                    dstRect.Width = src[i].Width;
                    dstRect.Height = src[i].Height;

                    // 描画
                    g.DrawImage(src[i], dstRect, 0, 0, src[i].Width, src[i].Height, GraphicsUnit.Pixel);

                    // 次の描画先
                    dstRect.X = dstRect.Right;
                }
            }
            return dst;
        }

        /// <summary>
        /// 画像を縦に結合する
        /// </summary>
        /// <param name="src">結合するBitmapの配列</param>
        /// <returns>結合されたBitmapオブジェクト</returns>
        private Bitmap ImageCombineV(Bitmap[] src)
        {
            // 結合後のサイズを計算
            int dstWidth = 0, dstHeight = 0;
            System.Drawing.Imaging.PixelFormat dstPixelFormat = System.Drawing.Imaging.PixelFormat.Format8bppIndexed;

            for (int i = 0; i < src.Length; i++)
            {
                if (dstWidth < src[i].Width) dstWidth = src[i].Width;
                dstHeight += src[i].Height;

                // 最大のビット数を検索
                if (Bitmap.GetPixelFormatSize(dstPixelFormat)
                    < Bitmap.GetPixelFormatSize(src[i].PixelFormat))
                {
                    dstPixelFormat = src[i].PixelFormat;
                }
            }

            var dst = new Bitmap(dstWidth, dstHeight, dstPixelFormat);
            var dstRect = new Rectangle();

            using (var g = Graphics.FromImage(dst))
            {
                for (int i = 0; i < src.Length; i++)
                {
                    dstRect.Width = src[i].Width;
                    dstRect.Height = src[i].Height;

                    // 描画
                    g.DrawImage(src[i], dstRect, 0, 0, src[i].Width, src[i].Height, GraphicsUnit.Pixel);

                    // 次の描画先
                    dstRect.Y = dstRect.Bottom;
                }
            }
            return dst;
        }

        private Bitmap ResizeBitmap(Bitmap original, int width, int height)
        {
            Bitmap bmpResize;
            Bitmap bmpResizeColor;
            Graphics graphics = null;

            System.Drawing.Drawing2D.InterpolationMode interpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;

            try
            {
                System.Drawing.Imaging.PixelFormat pf = original.PixelFormat;

                if (original.PixelFormat == System.Drawing.Imaging.PixelFormat.Format8bppIndexed)
                {
                    // モノクロの時は仮に24bitとする
                    pf = System.Drawing.Imaging.PixelFormat.Format24bppRgb;
                }

                bmpResizeColor = new Bitmap(width, height, pf);
                var dstRect = new RectangleF(-0.5f, -0.5f, width, height);
                var srcRect = new RectangleF(-0.5f, -0.5f, original.Width, original.Height);
                graphics = Graphics.FromImage(bmpResizeColor);
                graphics.Clear(Color.Transparent);
                graphics.InterpolationMode = interpolationMode;
                graphics.DrawImage(original, dstRect, srcRect, GraphicsUnit.Pixel);

            }
            finally
            {
                if (graphics != null)
                {
                    graphics.Dispose();
                }
            }

            // カラー画像のとき
            bmpResize = bmpResizeColor;

            return bmpResize;
        }

        public void SetNameLabel(Graphics graphics , string[] text)
        {
            try
            {
                //左上
                graphics.FillRectangle(LabelBackGround, 0, MvHeight - LabelHeight, LabelWidth, LabelHeight);
                DrawDisplayName(graphics, text[0],new Point(0 + MvWidth / 2, MvHeight - LabelHeight/2));

                //右上
                graphics.FillRectangle(LabelBackGround, MvWidth, MvHeight - LabelHeight, LabelWidth, LabelHeight);
                DrawDisplayName(graphics, text[1], new Point(MvWidth  + MvWidth / 2, MvHeight - LabelHeight / 2));

                //左上
                graphics.FillRectangle(LabelBackGround, 0, MvHeight * 2 - LabelHeight, LabelWidth, LabelHeight);
                DrawDisplayName(graphics, text[2], new Point(0 + MvWidth / 2, MvHeight * 2 - LabelHeight / 2));

                //左上
                graphics.FillRectangle(LabelBackGround, MvWidth, MvHeight * 2 - LabelHeight, LabelWidth, LabelHeight);
                DrawDisplayName(graphics, text[3], new Point(MvWidth + MvWidth / 2, MvHeight * 2 - LabelHeight / 2));
            }
            catch (Exception e)
            {

            }
        }

        private void DrawPrettyText(Graphics graphics, String text, float size, FontFamily family, Point origin, StringFormat format, Brush fill, Pen outline)
        {
            // make a text path
            GraphicsPath path = new GraphicsPath();
            path.AddString(text, family, 0, size, origin, format);

            // Draw the pretty text
            graphics.FillPath(fill, path);
            graphics.DrawPath(outline, path);
        }

        private void DrawDisplayName(Graphics graphics, String text ,Point origin)
        {
            // make a text path
            GraphicsPath path = new GraphicsPath();
            path.AddString(text, fontFamily, 0, fontSize, origin, textFormat);

            // Draw the pretty text
            graphics.FillPath(LabelForeGround, path);
            graphics.DrawPath(fontPen, path);
        }

        private void DrawNoneName(Graphics graphics, Point origin)
        {
            // make a text path
            GraphicsPath path = new GraphicsPath();
            path.AddString("未受信", fontFamily, 0, NotRecvFontSize, origin, textFormat);

            // Draw the pretty text
            graphics.FillPath(NotRecvForeGround, path);
            graphics.DrawPath(fontPen, path);
        }

        #endregion
    }
}
