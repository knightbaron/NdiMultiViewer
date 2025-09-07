using NdiMultiviewApp.Properties;
using NewTek;
using NewTek.NDI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;


namespace NdiMultiviewApp
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window
    {

        /// <summary>初期化状態</summary>
        private bool IsAppInitialized = false;

        /// <summary>設定</summary>
        private Setting mSetting = null;

        /// <summary>終了用Queue</summary>
        private ConcurrentQueue<bool> EndAppQueue = new ConcurrentQueue<bool>();

        /// <summary>MV情報・設定</summary>
        List<MvInfo> MV_INFO = new List<MvInfo>();

        /// <summary>NDI初期化状態</summary>
        private bool _ndiInitialized = false;

        /// <summary>定周期タイマー</summary>
        System.Timers.Timer PollingTimer = new System.Timers.Timer();

        #region NDI名称検索
        /// <summary>NDI名称検索スレッド</summary>
        Thread FindThread = null;
        #endregion

        #region NDI送信
        private Thread SenderThread = null;
        #endregion

        #region ログ
        private LogLib mLog = null;
        /// <summary>ログ保存先（デフォルト)</summary>
        private const string LogDefaultDir = "Log/";
        #endregion

        


        /// <summary>
        /// Bitmap用クラス
        /// </summary>
        private BitmapClass BitmapLib = new BitmapClass();


        public MainWindow()
        {
            InitializeComponent();
        }

        #region 初期化
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IsAppInitialized = Init();
            if (!IsAppInitialized)
            {
                this.Close();
                return;
            }
        }

        private List<string> NDILIST = new List<string>
        {
            "IKEGAMIRTX4060 (Test Pattern)",
            "IKEGAMIRTX4060 (Test Pattern 2)",
            "IKEGAMIRTX4060 (Test Pattern 3)",
            "IKEGAMIRTX4060 (Test Pattern 5)"
        };

        /// <summary>
        /// アプリ初期化
        /// </summary>
        /// <returns></returns>
        private bool Init()
        {
            try
            {
                mSetting = new Setting();
                mSetting.LogEnable = true;
                mSetting.LogDir = LogDefaultDir;
                for (int i = 0; i < 4;i++)
                {
                    MvSetting setting = new MvSetting();
                    setting.ResourceName = NDILIST[i];
                    setting.DisplayName = "TEST" + i.ToString();
                    mSetting.MvSetting.Add(setting);
                }
                mSetting.SendResourceName = "MultiViewer";

                //mSetting = (Setting)XmlFileTool.XmlFileRead("AppSetting.xml", mSetting);
                //if (mSetting == null)
                //{
                //    MessageBox.Show("アプリ設定ファイルの読み込みに失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                //    return false;
                //}

                if (mSetting.LogEnable)
                {
                    string LogDir = LogDefaultDir;
                    if (Directory.Exists(mSetting.LogDir))
                    {
                        LogDir = mSetting.LogDir;
                    }
                    if (!Directory.Exists(LogDir))
                    {
                        Directory.CreateDirectory(LogDir);
                    }
                    mSetting.LogDir = LogDir;

                    mLog = new LogLib();
                    if (!mLog.Init(LogDir , "AppLog"))
                    {
                        MessageBox.Show("ログの初期化に失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                }


                if (mSetting.MvSetting.Count != 4)
                {
                    LogWrite("Mv Count Error (Count : {0}", mSetting.MvSetting.Count);
                    MessageBox.Show("NDIのリソース数が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if ((mSetting.SendResourceName == null) | (mSetting.SendResourceName == String.Empty))
                {
                    LogWrite("SenderName Error");
                    MessageBox.Show("送信用NDI名称が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                string log = "Setting Info\n";
                log += String.Format("SendResourceName : {0}\n", mSetting.SendResourceName);
                log += "MultiviewSetting\n";
                for(int i = 0; i< mSetting.MvSetting.Count;i++)
                {
                    log += String.Format("Index : {0} -> ResourceName={1},DisplayName={2}\n",
                        i, mSetting.MvSetting[i].ResourceName, mSetting.MvSetting[i].DisplayName);
                }
                log += String.Format("IsDisplayName : {0}", mSetting.IsDisplayName);
                LogWrite(log);

                for (int i = 0; i < mSetting.MvSetting.Count; i++)
                {
                    MvInfo mvInfo = new MvInfo(mSetting.MvSetting[i]);
                    MV_INFO.Add(mvInfo);
                }

                _ndiInitialized = NDIlib.initialize();
                if (!_ndiInitialized)
                {
                    LogWrite("Cannot run NDI");
                    MessageBox.Show("NDIの初期化に失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                //NDIリソース検索スレッド起動
                FindThread = new Thread(new ThreadStart(FindThreadProc));
                FindThread.Start();

                //NDI送信スレッド
                SenderThread = new Thread(new ThreadStart(SenderThreadProc));
                SenderThread.Start();

                if (mSetting.IsDisplayName)
                {
                    LeftUp_Label.Content = mSetting.MvSetting[0].DisplayName;
                    RightUp_Label.Content = mSetting.MvSetting[1].DisplayName;
                    LeftDown_Label.Content = mSetting.MvSetting[2].DisplayName;
                    RightDown_Label.Content = mSetting.MvSetting[3].DisplayName;
                }

                PollingTimer.AutoReset = true;
                PollingTimer.Interval = 60 * 1000;
                PollingTimer.Elapsed += PollingTimer_Elapsed;
                PollingTimer.Start();

                LogWrite("Initialize Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("Init Exception\n{0}", e.ToString());
                MessageBox.Show("初期化にて例外が発生しました。");
                return false;
            }
        }

        #endregion

        #region 終了

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!e.IsRepeat
                & Keyboard.GetKeyStates(Key.LeftCtrl).HasFlag(KeyStates.Down)
                & Keyboard.GetKeyStates(Key.X).HasFlag(KeyStates.Down))
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    LogWrite("AppEnd By User");
                    this.Close();
                    return;
                }
            }

            //if (!e.IsRepeat
            //    & Keyboard.GetKeyStates(Key.LeftCtrl).HasFlag(KeyStates.Down)
            //    & Keyboard.GetKeyStates(Key.S).HasFlag(KeyStates.Down))
            //{
            //    BitmapLib.AppScreenShot();
            //}
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (IsAppInitialized)
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            End();
        }

        private void End()
        {
            try
            {
                LogWrite("End Accpet");
                EndAppQueue.Enqueue(true);
                Task.Delay(200).Wait();

                try
                {
                    if (FindThread != null)
                    {
                        FindThread.Abort();
                    }
                }
                catch { }

                try
                {
                    if (SenderThread != null)
                    {
                        SenderThread.Abort();
                    }
                }
                catch { }


                for (int i = 0; i < MV_INFO.Count; i++)
                {
                    try
                    {
                        if (MV_INFO[i].Thread != null)
                        {
                            MV_INFO[i].Thread.Abort();
                        }
                    }
                    catch { }
                }

                try
                {
                    if (PollingTimer != null)
                    {
                        PollingTimer.Stop();
                        PollingTimer = null;
                    }
                }
                catch { }

                if (_ndiInitialized)
                {
                    // Not required, but "correct". (see the SDK documentation)
                    NDIlib.destroy();
                }

                try
                {
                    if (mLog != null)
                    {
                        mLog.End();
                    }
                }
                catch { }
            }
            catch (Exception e)
            {
                LogWrite("End Exception\n{0}",e.ToString());
            }
        }

        #endregion

        #region リソース検索
        /// <summary>
        /// NDIリソース名称検索スレッド
        /// </summary>
        private void FindThreadProc()
        {
            LogWrite("FindThreadProc Activate");

            #region 初期化
            IntPtr groupsPtr = IntPtr.Zero;

            IntPtr extraIpsPtr = IntPtr.Zero;

            // how we want our find to operate
            NDIlib.find_create_t findDesc = new NDIlib.find_create_t()
            {
                // optional IntPtr to a UTF-8 string. See above.
                p_groups = groupsPtr,

                // also the ones on this computer - useful for debugging
                show_local_sources = true,

                // optional IntPtr to a UTF-8 string. See above.
                p_extra_ips = extraIpsPtr

            };

            // create our find instance
            IntPtr _findInstancePtr = NDIlib.find_create_v2(ref findDesc);

            // free our UTF-8 buffer if we created one
            if (groupsPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(groupsPtr);
            }

            if (extraIpsPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(extraIpsPtr);
            }

            // did it succeed?
            System.Diagnostics.Debug.Assert(_findInstancePtr != IntPtr.Zero, "Failed to create NDI find instance.");

            #endregion

            #region NDIリソース検索
            try
            {
                List<Source> ResourceList = new List<Source>();
                bool IsExsit = false;

                // Run for End
                while (EndAppQueue.IsEmpty)
                {
                    //すべてのリソースを検索済み、
                    if (IsAllResourceRecvStarted())
                    {
                        LogWrite("All Resource RecvStarted so Close Find Thread");
                        break;
                    }

                    //NDI未受信

                    // Wait up till 5 seconds to check for new sources to be added or removed
                    if (!NDIlib.find_wait_for_sources(_findInstancePtr, 5000))
                    {
                        //新規NDIリソースなし

                        // No new sources added !
                        //Console.WriteLine("No change to the sources found.");
                    }

                    else
                    {
                        //新規NDIリソースあり

                        // Get the updated list of sources
                        uint numSources = 0;
                        IntPtr p_sources = NDIlib.find_get_current_sources(_findInstancePtr, ref numSources);


                        // if sources == 0, then there was no change, keep your list
                        if (numSources > 0)
                        {
                            // the size of an NDIlib_source_t, for pointer offsets
                            int SourceSizeInBytes = Marshal.SizeOf(typeof(NDIlib.source_t));

                            // convert each unmanaged ptr into a managed NDIlib_source_t
                            for (int i = 0; i < numSources; i++)
                            {
                                // source ptr + (index * size of a source)
                                IntPtr p = IntPtr.Add(p_sources, (i * SourceSizeInBytes));

                                // marshal it to a managed source and assign to our list
                                NDIlib.source_t src = (NDIlib.source_t)Marshal.PtrToStructure(p, typeof(NDIlib.source_t));

                                // .Net doesn't handle marshaling UTF-8 strings properly
                                String name = UTF.Utf8ToString(src.p_ndi_name);

                                //Debug.Print("ResourceName : {0}", name);

                                IsExsit = false;
                                for (int s = 0; s < ResourceList.Count; s++)
                                {
                                    if (ResourceList[s].Name == name)
                                    {
                                        IsExsit = true;
                                        break;
                                    }
                                }

                                //新規NDIリソース
                                if (!IsExsit)
                                {
                                    LogWrite("New Resourse Conform : [{0}]", name);
                                    Source NewSource = new Source(src);
                                    ResourceList.Add(NewSource);
                                }
                            }
                        }
                    }

                    if (ResourceList.Count > 0)
                    {
                        foreach (Source src in ResourceList)
                        {
                            for (int index = 0; index < MV_INFO.Count; index++)
                            {
                                if (MV_INFO[index].Setting.ResourceName == src.Name)
                                {
                                    if (MV_INFO[index].IsThreadActivate == false)
                                    {
                                        LogWrite("NDI Recv Request Index : {0} (Name : {1})", index,src.Name);
                                        Source source = new Source(src);
                                        MV_INFO[index].IsThreadActivate = Connect(index,source);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("FindThreadProc Exception\n{0}", e.ToString());
                }
            }
            finally
            {
                #region 終了処理
                try
                {
                    // Destroy the NDI find instance
                    NDIlib.find_destroy(_findInstancePtr);

                    LogWrite("NDI Finder Destroy Success");
                }
                catch (Exception e)
                {
                    LogWrite("NDI Finder Destroy Exception\n{0}", e.ToString());
                }
                #endregion
            }
            #endregion

            LogWrite("FindThreadProc End");
        }

        private bool IsAllResourceRecvStarted()
        { 
            bool isRecvThreadActive = true;
            foreach(MvInfo info in MV_INFO)
            {
                if (!info.IsThreadActivate)
                {
                    isRecvThreadActive = false;
                }
            }

            return isRecvThreadActive;
        }

        #endregion

        #region 受信

        private bool Connect(int index , Source source)
        {
            try
            {
                LogWrite("Connect Accept");

                // Sanity
                if (source == null || String.IsNullOrEmpty(source.Name))
                {
                    LogWrite("Source Name is NULL");
                    return false;
                }
                NDIlib.source_t source_t = new NDIlib.source_t()
                {
                    p_ndi_name = UTF.StringToUtf8(source.Name)
                };

                // make a description of the receiver we want
                NDIlib.recv_create_v3_t recvDescription = new NDIlib.recv_create_v3_t()
                {
                    source_to_connect_to = source_t,
                    color_format = NDIlib.recv_color_format_e.recv_color_format_BGRX_BGRA,
                    bandwidth = NDIlib.recv_bandwidth_e.recv_bandwidth_highest,
                    allow_video_fields = false,
                    p_ndi_recv_name = UTF.StringToUtf8(MV_INFO[index].RecvName)
                };

                MV_INFO[index]._recvInstancePtr = NDIlib.recv_create_v3(ref recvDescription);

                Marshal.FreeHGlobal(source_t.p_ndi_name);
                Marshal.FreeHGlobal(recvDescription.p_ndi_recv_name);

                if (MV_INFO[index]._recvInstancePtr == IntPtr.Zero)
                {
                    LogWrite("Failed to create NDI receive instance");
                    return false;
                }
                System.Diagnostics.Debug.Assert(MV_INFO[index]._recvInstancePtr != IntPtr.Zero, "Failed to create NDI receive instance.");

                if (MV_INFO[index]._recvInstancePtr != IntPtr.Zero)
                {
                    //SetTallyIndicators(false, false);

                    string name = MV_INFO[index].RecvName + "Thread";

                    switch (index)
                    {
                        case 0:
                            MV_INFO[index].Thread = new Thread(RecvLeftUp) { IsBackground = true, Name = name };
                            MV_INFO[index].Thread.Start();

                            break;

                        case 1:
                            MV_INFO[index].Thread = new Thread(RecvRightUp) { IsBackground = true, Name = name };
                            MV_INFO[index].Thread.Start();

                            break;

                        case 2:
                            MV_INFO[index].Thread = new Thread(RecvLeftDown) { IsBackground = true, Name = name };
                            MV_INFO[index].Thread.Start();

                            break;

                        case 3:
                            MV_INFO[index].Thread = new Thread(RecvRightDown) { IsBackground = true, Name = name };
                            MV_INFO[index].Thread.Start();

                            break;
                    }

                }
                LogWrite("Connect Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("Connect Exception : {0}\n", e.ToString());
                return false;
            }
        }

        private void RecvLeftUp()
        {
            //描画ビットマップ
            WriteableBitmap VideoBitmap = null;
            int Index = 0;
            bool IsRecvFrame = false;

            try
            {
                LogWrite("RecvLeftUp Activate");

                while (MV_INFO[Index]._recvInstancePtr != IntPtr.Zero && EndAppQueue.IsEmpty)
                {
                    // The descriptors
                    NDIlib.video_frame_v2_t videoFrame = new NDIlib.video_frame_v2_t();
                    NDIlib.audio_frame_v2_t audioFrame = new NDIlib.audio_frame_v2_t();
                    NDIlib.metadata_frame_t metadataFrame = new NDIlib.metadata_frame_t();

                    switch (NDIlib.recv_capture_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame, ref audioFrame, ref metadataFrame, 1000))
                    {
                        // No data
                        case NDIlib.frame_type_e.frame_type_none:
                            // No data received
                            if (IsRecvFrame)
                            {
                                Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    IsLeftUp_Label.Visibility = Visibility.Visible;
                                }));
                                IsRecvFrame = false;
                                MV_INFO[Index].BitNone();
                            }
                            break;

                        // Video data
                        case NDIlib.frame_type_e.frame_type_video:

                            // if not enabled, just discard
                            // this can also occasionally happen when changing sources
                            if (videoFrame.p_data == IntPtr.Zero)
                            {
                                // alreays free received frames
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                break;
                            }

                            // get all our info so that we can free the frame
                            int yres = (int)videoFrame.yres;
                            int xres = (int)videoFrame.xres;

                            // quick and dirty aspect ratio correction for non-square pixels - SD 4:3, 16:9, etc.
                            double dpiX = 96.0 * (videoFrame.picture_aspect_ratio / ((double)xres / (double)yres));

                            int stride = (int)videoFrame.line_stride_in_bytes;
                            int bufferSize = yres * stride;

                            // We need to be on the UI thread to write to our bitmap
                            // Not very efficient, but this is just an example
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                // resize the writeable if needed
                                if (VideoBitmap == null ||
                                        VideoBitmap.PixelWidth != xres ||
                                        VideoBitmap.PixelHeight != yres ||
                                        VideoBitmap.DpiX != dpiX)
                                {
                                    VideoBitmap = new WriteableBitmap(xres, yres, dpiX, 96.0, PixelFormats.Pbgra32, null);

                                    LeftUp.Source = VideoBitmap;
                                }

                                // update the writeable bitmap
                                VideoBitmap.WritePixels(new Int32Rect(0, 0, xres, yres), videoFrame.p_data, bufferSize, stride);

                                // free frames that were received AFTER use!
                                // This writepixels call is dispatched, so we must do it inside this scope.
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                MV_INFO[Index].BitUpdate((VideoBitmap));

                                if (!IsRecvFrame)
                                {
                                    IsLeftUp_Label.Visibility = Visibility.Hidden;
                                    IsRecvFrame = true;
                                }
                            }));

                            break;

                        #region 映像以外
                        // frame settings - check for extended functionality
                        case NDIlib.frame_type_e.frame_type_status_change:
                            // check for PTZ
                            bool IsPtz = NDIlib.recv_ptz_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for recording
                            bool IsRecordingSupported = NDIlib.recv_recording_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for a web control URL
                            // We must free this string ptr if we get one.
                            IntPtr webUrlPtr = NDIlib.recv_get_web_control(MV_INFO[Index]._recvInstancePtr);
                            if (webUrlPtr == IntPtr.Zero)
                            {
                                string WebControlUrl = String.Empty;
                            }
                            else
                            {
                                //// convert to managed String
                                //string WebControlUrl = NDIlib(webUrlPtr);

                                // Don't forget to free the string ptr
                                NDIlib.recv_free_string(MV_INFO[Index]._recvInstancePtr, webUrlPtr);
                            }

                            break;

                        // audio is beyond the scope of this example
                        case NDIlib.frame_type_e.frame_type_audio:
                            // free the frame that was received
                            NDIlib.recv_free_audio_v2(MV_INFO[Index]._recvInstancePtr, ref audioFrame);

                            break;

                        // Metadata
                        case NDIlib.frame_type_e.frame_type_metadata:

                            // free frames that were received
                            NDIlib.recv_free_metadata(MV_INFO[Index]._recvInstancePtr, ref metadataFrame);
                            break;
                        #endregion
                    }
                }
            }
            catch (Exception e)
            {
                LogWrite("RecvLeftUp Exception\n{0}", e.ToString());
            }
            finally
            {
                MV_INFO[Index].IsThreadActivate = false;
            }

            LogWrite("RecvLeftUp DeActivate");
        }

        private void RecvRightUp()
        {
            //描画ビットマップ
            WriteableBitmap VideoBitmap = null;
            int Index = 1;
            bool IsRecvFrame = false;

            try
            {
                LogWrite("RecvRightUp Activate");

                while (MV_INFO[Index]._recvInstancePtr != IntPtr.Zero && EndAppQueue.IsEmpty)
                {
                    // The descriptors
                    NDIlib.video_frame_v2_t videoFrame = new NDIlib.video_frame_v2_t();
                    NDIlib.audio_frame_v2_t audioFrame = new NDIlib.audio_frame_v2_t();
                    NDIlib.metadata_frame_t metadataFrame = new NDIlib.metadata_frame_t();

                    switch (NDIlib.recv_capture_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame, ref audioFrame, ref metadataFrame, 1000))
                    {
                        // No data
                        case NDIlib.frame_type_e.frame_type_none:
                            // No data received
                            if (IsRecvFrame)
                            {
                                Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    IsRightUp_Label.Visibility = Visibility.Visible;
                                }));
                                IsRecvFrame = false;
                                MV_INFO[Index].BitNone();
                            }
                            break;

                        // Video data
                        case NDIlib.frame_type_e.frame_type_video:

                            // if not enabled, just discard
                            // this can also occasionally happen when changing sources
                            if (videoFrame.p_data == IntPtr.Zero)
                            {
                                // alreays free received frames
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                break;
                            }

                            // get all our info so that we can free the frame
                            int yres = (int)videoFrame.yres;
                            int xres = (int)videoFrame.xres;

                            // quick and dirty aspect ratio correction for non-square pixels - SD 4:3, 16:9, etc.
                            double dpiX = 96.0 * (videoFrame.picture_aspect_ratio / ((double)xres / (double)yres));

                            int stride = (int)videoFrame.line_stride_in_bytes;
                            int bufferSize = yres * stride;

                            // We need to be on the UI thread to write to our bitmap
                            // Not very efficient, but this is just an example
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                // resize the writeable if needed
                                if (VideoBitmap == null ||
                                        VideoBitmap.PixelWidth != xres ||
                                        VideoBitmap.PixelHeight != yres ||
                                        VideoBitmap.DpiX != dpiX)
                                {
                                    VideoBitmap = new WriteableBitmap(xres, yres, dpiX, 96.0, PixelFormats.Pbgra32, null);

                                    RightUp.Source = VideoBitmap;
                                }

                                // update the writeable bitmap
                                VideoBitmap.WritePixels(new Int32Rect(0, 0, xres, yres), videoFrame.p_data, bufferSize, stride);

                                // free frames that were received AFTER use!
                                // This writepixels call is dispatched, so we must do it inside this scope.
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                MV_INFO[Index].BitUpdate((VideoBitmap));

                                if (!IsRecvFrame)
                                {
                                    IsRightUp_Label.Visibility = Visibility.Hidden;
                                    IsRecvFrame = true;
                                }
                            }));

                            break;

                        #region 映像以外
                        // frame settings - check for extended functionality
                        case NDIlib.frame_type_e.frame_type_status_change:
                            // check for PTZ
                            bool IsPtz = NDIlib.recv_ptz_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for recording
                            bool IsRecordingSupported = NDIlib.recv_recording_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for a web control URL
                            // We must free this string ptr if we get one.
                            IntPtr webUrlPtr = NDIlib.recv_get_web_control(MV_INFO[Index]._recvInstancePtr);
                            if (webUrlPtr == IntPtr.Zero)
                            {
                                string WebControlUrl = String.Empty;
                            }
                            else
                            {
                                //// convert to managed String
                                //string WebControlUrl = NDIlib(webUrlPtr);

                                // Don't forget to free the string ptr
                                NDIlib.recv_free_string(MV_INFO[Index]._recvInstancePtr, webUrlPtr);
                            }

                            break;

                        // audio is beyond the scope of this example
                        case NDIlib.frame_type_e.frame_type_audio:
                            // free the frame that was received
                            NDIlib.recv_free_audio_v2(MV_INFO[Index]._recvInstancePtr, ref audioFrame);
                            break;

                        // Metadata
                        case NDIlib.frame_type_e.frame_type_metadata:
                            // free frames that were received
                            NDIlib.recv_free_metadata(MV_INFO[Index]._recvInstancePtr, ref metadataFrame);
                            break;
                            #endregion
                    }
                }
            }
            catch (Exception e)
            {
                LogWrite("RecvRightUp Exception\n{0}", e.ToString());
            }
            finally
            {
                MV_INFO[Index].IsThreadActivate = false;
            }

            LogWrite("RecvRightUp DeActivate");
        }

        private void RecvLeftDown()
        {
            //描画ビットマップ
            WriteableBitmap VideoBitmap = null;
            int Index = 2;
            bool IsRecvFrame = false;

            try
            {
                LogWrite("RecvLeftDown Activate");
                while (MV_INFO[Index]._recvInstancePtr != IntPtr.Zero && EndAppQueue.IsEmpty)
                {
                    // The descriptors
                    NDIlib.video_frame_v2_t videoFrame = new NDIlib.video_frame_v2_t();
                    NDIlib.audio_frame_v2_t audioFrame = new NDIlib.audio_frame_v2_t();
                    NDIlib.metadata_frame_t metadataFrame = new NDIlib.metadata_frame_t();

                    switch (NDIlib.recv_capture_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame, ref audioFrame, ref metadataFrame, 1000))
                    {
                        // No data
                        case NDIlib.frame_type_e.frame_type_none:
                            // No data received
                            if (IsRecvFrame)
                            {
                                Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    IsLeftDown_Label.Visibility = Visibility.Visible;
                                }));
                                IsRecvFrame = false;
                                MV_INFO[Index].BitNone();
                            }
                            break;

                        // Video data
                        case NDIlib.frame_type_e.frame_type_video:

                            // if not enabled, just discard
                            // this can also occasionally happen when changing sources
                            if (videoFrame.p_data == IntPtr.Zero)
                            {
                                // alreays free received frames
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                break;
                            }

                            // get all our info so that we can free the frame
                            int yres = (int)videoFrame.yres;
                            int xres = (int)videoFrame.xres;

                            // quick and dirty aspect ratio correction for non-square pixels - SD 4:3, 16:9, etc.
                            double dpiX = 96.0 * (videoFrame.picture_aspect_ratio / ((double)xres / (double)yres));

                            int stride = (int)videoFrame.line_stride_in_bytes;
                            int bufferSize = yres * stride;

                            // We need to be on the UI thread to write to our bitmap
                            // Not very efficient, but this is just an example
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                // resize the writeable if needed
                                if (VideoBitmap == null ||
                                        VideoBitmap.PixelWidth != xres ||
                                        VideoBitmap.PixelHeight != yres ||
                                        VideoBitmap.DpiX != dpiX)
                                {
                                    VideoBitmap = new WriteableBitmap(xres, yres, dpiX, 96.0, PixelFormats.Pbgra32, null);

                                    LeftDown.Source = VideoBitmap;
                                }

                                // update the writeable bitmap
                                VideoBitmap.WritePixels(new Int32Rect(0, 0, xres, yres), videoFrame.p_data, bufferSize, stride);

                                // free frames that were received AFTER use!
                                // This writepixels call is dispatched, so we must do it inside this scope.
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                MV_INFO[Index].BitUpdate((VideoBitmap));

                                if (!IsRecvFrame)
                                {
                                    IsLeftDown_Label.Visibility = Visibility.Hidden;
                                    IsRecvFrame = true;
                                }
                            }));

                            break;

                        #region 映像以外
                        // frame settings - check for extended functionality
                        case NDIlib.frame_type_e.frame_type_status_change:
                            // check for PTZ
                            bool IsPtz = NDIlib.recv_ptz_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for recording
                            bool IsRecordingSupported = NDIlib.recv_recording_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for a web control URL
                            // We must free this string ptr if we get one.
                            IntPtr webUrlPtr = NDIlib.recv_get_web_control(MV_INFO[Index]._recvInstancePtr);
                            if (webUrlPtr == IntPtr.Zero)
                            {
                                string WebControlUrl = String.Empty;
                            }
                            else
                            {
                                //// convert to managed String
                                //string WebControlUrl = NDIlib(webUrlPtr);

                                // Don't forget to free the string ptr
                                NDIlib.recv_free_string(MV_INFO[Index]._recvInstancePtr, webUrlPtr);
                            }

                            break;

                        // audio is beyond the scope of this example
                        case NDIlib.frame_type_e.frame_type_audio:
                            // free the frame that was received
                            NDIlib.recv_free_audio_v2(MV_INFO[Index]._recvInstancePtr, ref audioFrame);

                            break;

                        // Metadata
                        case NDIlib.frame_type_e.frame_type_metadata:

                            // free frames that were received
                            NDIlib.recv_free_metadata(MV_INFO[Index]._recvInstancePtr, ref metadataFrame);
                            break;
                        #endregion
                    }
                }
            }
            catch (Exception e)
            {
                LogWrite("RecvLeftDown Exception\n{0}", e.ToString());
            }
            finally
            {
                MV_INFO[Index].IsThreadActivate = false;
            }

            LogWrite("RecvLeftDown DeActivate");
        }

        private void RecvRightDown()
        {
            //描画ビットマップ
            WriteableBitmap VideoBitmap = null;
            int Index = 3;
            bool IsRecvFrame = false;

            try
            {
                LogWrite("RecvRightDown Activate");
                while (MV_INFO[Index]._recvInstancePtr != IntPtr.Zero && EndAppQueue.IsEmpty)
                {
                    // The descriptors
                    NDIlib.video_frame_v2_t videoFrame = new NDIlib.video_frame_v2_t();
                    NDIlib.audio_frame_v2_t audioFrame = new NDIlib.audio_frame_v2_t();
                    NDIlib.metadata_frame_t metadataFrame = new NDIlib.metadata_frame_t();

                    switch (NDIlib.recv_capture_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame, ref audioFrame, ref metadataFrame, 1000))
                    {
                        // No data
                        case NDIlib.frame_type_e.frame_type_none:
                            // No data received
                            if (IsRecvFrame)
                            {
                                Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    IsRightDown_Label.Visibility = Visibility.Visible;
                                }));
                                IsRecvFrame = false;
                                MV_INFO[Index].BitNone();
                            }
                            break;

                        // Video data
                        case NDIlib.frame_type_e.frame_type_video:

                            // if not enabled, just discard
                            // this can also occasionally happen when changing sources
                            if (videoFrame.p_data == IntPtr.Zero)
                            {
                                // alreays free received frames
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);

                                break;
                            }

                            // get all our info so that we can free the frame
                            int yres = (int)videoFrame.yres;
                            int xres = (int)videoFrame.xres;

                            // quick and dirty aspect ratio correction for non-square pixels - SD 4:3, 16:9, etc.
                            double dpiX = 96.0 * (videoFrame.picture_aspect_ratio / ((double)xres / (double)yres));

                            int stride = (int)videoFrame.line_stride_in_bytes;
                            int bufferSize = yres * stride;

                            // We need to be on the UI thread to write to our bitmap
                            // Not very efficient, but this is just an example
                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                // resize the writeable if needed
                                if (VideoBitmap == null ||
                                        VideoBitmap.PixelWidth != xres ||
                                        VideoBitmap.PixelHeight != yres ||
                                        VideoBitmap.DpiX != dpiX)
                                {
                                    VideoBitmap = new WriteableBitmap(xres, yres, dpiX, 96.0, PixelFormats.Pbgra32, null);

                                    RightDown.Source = VideoBitmap;
                                }

                                // update the writeable bitmap
                                VideoBitmap.WritePixels(new Int32Rect(0, 0, xres, yres), videoFrame.p_data, bufferSize, stride);

                                // free frames that were received AFTER use!
                                // This writepixels call is dispatched, so we must do it inside this scope.
                                NDIlib.recv_free_video_v2(MV_INFO[Index]._recvInstancePtr, ref videoFrame);


                                MV_INFO[Index].BitUpdate((VideoBitmap));

                                if (!IsRecvFrame)
                                {
                                    IsRightDown_Label.Visibility = Visibility.Hidden;
                                    IsRecvFrame = true;
                                }
                            }));

                            break;

                        #region 映像以外
                        // frame settings - check for extended functionality
                        case NDIlib.frame_type_e.frame_type_status_change:
                            // check for PTZ
                            bool IsPtz = NDIlib.recv_ptz_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for recording
                            bool IsRecordingSupported = NDIlib.recv_recording_is_supported(MV_INFO[Index]._recvInstancePtr);

                            // Check for a web control URL
                            // We must free this string ptr if we get one.
                            IntPtr webUrlPtr = NDIlib.recv_get_web_control(MV_INFO[Index]._recvInstancePtr);
                            if (webUrlPtr == IntPtr.Zero)
                            {
                                string WebControlUrl = String.Empty;
                            }
                            else
                            {
                                //// convert to managed String
                                //string WebControlUrl = NDIlib(webUrlPtr);

                                // Don't forget to free the string ptr
                                NDIlib.recv_free_string(MV_INFO[Index]._recvInstancePtr, webUrlPtr);
                            }

                            break;

                        // audio is beyond the scope of this example
                        case NDIlib.frame_type_e.frame_type_audio:
                            // free the frame that was received
                            NDIlib.recv_free_audio_v2(MV_INFO[Index]._recvInstancePtr, ref audioFrame);
                            break;

                        // Metadata
                        case NDIlib.frame_type_e.frame_type_metadata:
                            // free frames that were received
                            NDIlib.recv_free_metadata(MV_INFO[Index]._recvInstancePtr, ref metadataFrame);
                            break;
                        #endregion
                    }
                }
            }
            catch (Exception e)
            {
                LogWrite("RecvRightDown Exception\n{0}", e.ToString());
            }
            finally
            {
                MV_INFO[Index].IsThreadActivate = false;
            }

            LogWrite("RecvRightDown DeActivate");
        }

        #endregion


        #region 送信

        private void SenderThreadProc()
        {
            LogWrite("SenderThread Activate");
            try
            {
                string[] DisplayName = new string[] 
                { 
                    mSetting.MvSetting[0].DisplayName,
                    mSetting.MvSetting[1].DisplayName,
                    mSetting.MvSetting[2].DisplayName,
                    mSetting.MvSetting[3].DisplayName
                };

                Bitmap Leftup = null;
                Bitmap Rightup = null;
                Bitmap Leftdown = null;
                Bitmap Rightdown = null;

                Bitmap MultiView = null;

                // When creating the sender use the Managed NDIlib Send example as the failover for this sender
                // Therefore if you run both examples and then close this one it demonstrates failover in action
                String failoverName = String.Format("{0} (NDIlib Send Example)", System.Net.Dns.GetHostName());

                // this will show up as a source named "Example" with all other settings at their defaults
                using (Sender sendInstance = new Sender(mSetting.SendResourceName, true, false, null, failoverName))
                {
                    // We are going to create a 1920x1080 16:9 frame at 29.97Hz, progressive (default).
                    // We are also going to create an audio frame with enough for 1700 samples for a bit of safety,
                    // but 1602 should be enough using our settings as long as we don't overrun the buffer.
                    // 48khz, stereo in the example.
                    using (VideoFrame videoFrame = new VideoFrame(1920, 1080, (16.0f / 9.0f), 30000, 1001))
                    using (Bitmap bmp = new Bitmap(videoFrame.Width, videoFrame.Height, videoFrame.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, videoFrame.BufferPtr))
                    using (Graphics graphics = Graphics.FromImage(bmp))
                    {
                        while (EndAppQueue.IsEmpty)
                        {
                            // are we connected to anyone?
                            if (sendInstance.GetConnections(10000) < 1)
                            {
                                Task.Delay(100).Wait();
                                continue;
                            }

                            //受信あり
                            Leftup = MV_INFO[0].BitGet();
                            Rightup = MV_INFO[1].BitGet();
                            Leftdown = MV_INFO[2].BitGet();
                            Rightdown = MV_INFO[3].BitGet();

                            if ((Leftup == null) | (Rightup == null) | (Leftdown == null) | (Rightdown == null))
                            {
                                continue;
                            }

                            if (!BitmapLib.MultiView(new Bitmap[]{Leftup,Rightup,Leftdown,Rightdown} , out MultiView))
                            {
                                continue;
                            }

                            if (MultiView == null)
                            {
                                continue;
                            }
                            graphics.DrawImage(MultiView,new System.Drawing.Point(0,0));

                            if (mSetting.IsDisplayName)
                            {
                                BitmapLib.SetNameLabel(graphics, DisplayName);
                            }

                            sendInstance.Send(videoFrame);
                        }
                    }
                }    
            }
            catch(Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("SenderThread Exception\n{0}", e.ToString());
                }
            }

            LogWrite("SenderThread DeActivate");
        }

        #endregion

        #region 

        /// <summary>
        /// 定周期
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        /// <exception cref="NotImplementedException"></exception>
        private void PollingTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            GC.Collect();
        }

        #endregion


        #region ログ

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        public void LogWrite(string fmt, params object[] args)
        {
            try
            {
                if (fmt == null) { return; }

                if ((mSetting == null) | (mSetting.LogEnable == false) | (mLog == null)) { return; }

                mLog.LogWrite(fmt, args);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        public void LogWrite(string fmt)
        {
            try
            {
                if (fmt == null) { return; }

                if ((mSetting == null) | (mSetting.LogEnable == false) | (mLog == null)) { return; }

                mLog.LogWrite(fmt);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        #endregion
    }
}
