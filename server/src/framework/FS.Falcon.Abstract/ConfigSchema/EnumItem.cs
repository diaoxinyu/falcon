using System;
using System.Collections.Generic;
using System.Text;

namespace FS.Falcon.Abstract.ConfigSchema
{
    public class EnumItem
    {
        public int Index { get; set; }
        public string Value { get; set; }

        public string DisplayName { get; set; }

        /// <summary>
        /// 创建枚举项
        /// </summary>
        /// <param name="index">索引</param>
        /// <param name="value">值</param>
        /// <param name="displayName">显示名称（如果为 null，则使用 value）</param>
        /// <returns>枚举项实例</returns>
        public static EnumItem Create(int index, string value, string? displayName = null)
        {
            return new EnumItem
            {
                Index = index,
                Value = value,
                DisplayName = displayName ?? value
            };
        }
    }
}
