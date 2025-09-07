using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace NdiMultiviewApp
{
    //public class FrameUpdateEvArgs
    //{
    //    public int Index = -1;

    //    public WriteableBitmap Bitmap { get; set; } = null;

    //    public FrameUpdateEvArgs(int index, WriteableBitmap bitmap)
    //    {
    //        Index = index;
    //        Bitmap = bitmap;
    //    }
    //}


    public class MvInfo
    {
        public MvSetting Setting { get; set; } = null;

        public Thread Thread { get; set; } = null;

        public IntPtr _recvInstancePtr { get; set; } = IntPtr.Zero;

        public string RecvName { get; set; } = null;

        public bool IsThreadActivate { get; set; } = false;

        public Bitmap Bitmap { get; set; } = null;

        private object BitLock = new object();

        private BitmapClass BitLib = new BitmapClass();

        public MvInfo(MvSetting setting)
        {
            Setting = setting;
            Thread = null;
            RecvName = setting.DisplayName;
            _recvInstancePtr = IntPtr.Zero;
            IsThreadActivate = false;
            Bitmap = null;

            BitLib.Init();
        }

        public void BitNone()
        {
            lock (BitLock)
            {
                Bitmap = BitLib.EMPTY_BIT;
            }
        }

        public void BitUpdate(WriteableBitmap bit)
        {
            Bitmap data = null;
            if (BitLib.WritableBitToBitmap(bit , out data))
            {
                lock (BitLock)
                {
                    Bitmap = new Bitmap(data);
                }
            }
        }

        public Bitmap BitGet()
        {
            Bitmap data = null;
            lock (BitLock)
            {
                data = Bitmap;
            }

            if (data == null)
            {
                data = BitLib.EMPTY_BIT;
            }

            return data;
        }
    }
}
