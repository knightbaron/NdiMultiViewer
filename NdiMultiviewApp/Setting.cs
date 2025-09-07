using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiMultiviewApp
{
    [XmlType("Setting")]
    public class Setting
    {
        /// <summary>ログ出力設定</summary>
        [XmlElement("LogEnable")]
        public bool LogEnable { get; set; } = false;

        /// <summary>ログ出力先</summary>
        [XmlElement("LogDir")]
        public string LogDir { get; set; } = string.Empty;

        /// <summary>NDI出力名称</summary>
        [XmlElement("SendResourceName")]
        public string SendResourceName { get; set; } = string.Empty;

        /// <summary>名称表示有無</summary>
        [XmlElement("IsDisplayName")]
        public bool IsDisplayName { get; set; } = true;

        /// <summary>MV情報</summary>
        [XmlElement("MvSetting")]
        public List<MvSetting> MvSetting { get; set; } = new List<MvSetting>();

    }

    [XmlType("MvSetting")]
    public class MvSetting
    {
        /// <summary>NDIリソース名称</summary>
        [XmlElement("ResourceName")]
        public string ResourceName { get; set; } = String.Empty;

        /// <summary>表示名称</summary>
        [XmlElement("DisplayName")]
        public string DisplayName { get; set; } = String.Empty;
    }
}
