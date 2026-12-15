using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.Numerics;
using System.Text;
using Windows.System;

namespace MagicApp.Pages
{
    public sealed partial class HexConvertPage : Page
    {
        private bool _isSyncing = false;
        private const string Base36Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        public HexConvertPage()
        {
            InitializeComponent();
            InitBaseComboBoxes();
        }

        /// <summary>
        /// 初始化 2-36 进制下拉框，并设置默认显示值（不改变默认单选框）
        /// </summary>
        private void InitBaseComboBoxes()
        {
            _isSyncing = true;
            try
            {
                CbInputBase.Items.Clear();
                CbOutputBase.Items.Clear();

                for (int i = 2; i <= 36; i++)
                {
                    var inputItem = new ComboBoxItem { Content = $"{i}进制", Tag = i };
                    inputItem.Tapped += (s, args) =>
                    {
                        if (!_isSyncing) RbInputCustom.IsChecked = true;
                    };
                    CbInputBase.Items.Add(inputItem);

                    var outputItem = new ComboBoxItem { Content = $"{i}进制", Tag = i };
                    outputItem.Tapped += (s, args) =>
                    {
                        if (!_isSyncing) RbOutputCustom.IsChecked = true;
                    };
                    CbOutputBase.Items.Add(outputItem);
                }

                // 默认下拉框显示：输入 10 进制、输出 16 进制
                CbInputBase.SelectedIndex = 10 - 2;
                CbOutputBase.SelectedIndex = 16 - 2;
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void InputCustomRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_isSyncing || CbInputBase == null) return;
            if (CbInputBase.SelectedIndex < 0)
            {
                _isSyncing = true;
                try
                {
                    CbInputBase.SelectedIndex = 10 - 2;
                }
                finally
                {
                    _isSyncing = false;
                }
            }
        }

        private void OutputCustomRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_isSyncing || CbOutputBase == null) return;
            if (CbOutputBase.SelectedIndex < 0)
            {
                _isSyncing = true;
                try
                {
                    CbOutputBase.SelectedIndex = 16 - 2;
                }
                finally
                {
                    _isSyncing = false;
                }
            }
        }

        private void CbInputBase_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing || RbInputCustom == null) return;
            if (CbInputBase.SelectedIndex >= 0)
            {
                _isSyncing = true;
                try
                {
                    RbInputCustom.IsChecked = true;
                }
                finally
                {
                    _isSyncing = false;
                }
            }
        }

        private void CbOutputBase_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing || RbOutputCustom == null) return;
            if (CbOutputBase.SelectedIndex >= 0)
            {
                _isSyncing = true;
                try
                {
                    RbOutputCustom.IsChecked = true;
                }
                finally
                {
                    _isSyncing = false;
                }
            }
        }

        private int GetSelectedInputBase()
        {
            // 如果自定义圆框被选中，读取下拉框
            if (RbInputCustom?.IsChecked == true)
            {
                if (CbInputBase.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int val))
                    return val;
                return 10;
            }

            if (RbInput2?.IsChecked == true) return 2;
            if (RbInput8?.IsChecked == true) return 8;
            if (RbInput10?.IsChecked == true) return 10;
            if (RbInput16?.IsChecked == true) return 16;

            return 10;
        }

        private int GetSelectedOutputBase()
        {
            // 如果自定义圆框被选中，读取下拉框
            if (RbOutputCustom?.IsChecked == true)
            {
                if (CbOutputBase.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int val))
                    return val;
                return 16;
            }

            if (RbOutput2?.IsChecked == true) return 2;
            if (RbOutput8?.IsChecked == true) return 8;
            if (RbOutput10?.IsChecked == true) return 10;
            if (RbOutput16?.IsChecked == true) return 16;

            return 16;
        }

        private void TxtInput_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                PerformConvert();
            }
        }

        private void BtnConvert_Click(object sender, RoutedEventArgs e)
        {
            PerformConvert();
        }

        private void PerformConvert()
        {
            StatusInfoBar.IsOpen = false;
            string input = TxtInput.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                TxtResult.Text = string.Empty;
                ShowStatus("请输入要转换的数值。", InfoBarSeverity.Warning);
                return;
            }

            int fromBase = GetSelectedInputBase();
            int toBase = GetSelectedOutputBase();

            if (!TryParseToBigInteger(input, fromBase, out BigInteger number))
            {
                TxtResult.Text = string.Empty;

                string validChars = fromBase <= 10
                    ? $"0-{fromBase - 1}"
                    : $"0-9, A-{(char)('A' + fromBase - 11)}";

                ShowStatus($"输入无效：包含不符合 {fromBase} 进制 的字符（有效字符：{validChars}）。", InfoBarSeverity.Error);
                return;
            }

            TxtResult.Text = ConvertFromBigInteger(number, toBase);
        }

        private bool TryParseToBigInteger(string input, int fromBase, out BigInteger result)
        {
            result = BigInteger.Zero;
            bool isNegative = false;
            int startIndex = 0;

            if (input[0] == '-')
            {
                isNegative = true;
                startIndex = 1;
            }
            else if (input[0] == '+')
            {
                startIndex = 1;
            }

            if (startIndex >= input.Length) return false;

            BigInteger value = BigInteger.Zero;
            for (int i = startIndex; i < input.Length; i++)
            {
                char c = char.ToUpperInvariant(input[i]);
                int digit;

                if (c >= '0' && c <= '9') digit = c - '0';
                else if (c >= 'A' && c <= 'Z') digit = c - 'A' + 10;
                else return false;

                if (digit >= fromBase) return false;

                value = value * fromBase + digit;
            }

            result = isNegative ? -value : value;
            return true;
        }

        private string ConvertFromBigInteger(BigInteger value, int toBase)
        {
            if (value == 0) return "0";

            bool isNegative = value < 0;
            if (isNegative) value = -value;

            StringBuilder sb = new StringBuilder();

            while (value > 0)
            {
                BigInteger remainder = value % toBase;
                sb.Insert(0, Base36Chars[(int)remainder]);
                value /= toBase;
            }

            if (isNegative) sb.Insert(0, '-');
            return sb.ToString();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            TxtInput.Text = string.Empty;
            TxtResult.Text = string.Empty;
            StatusInfoBar.IsOpen = false;
        }

        private void ShowStatus(string message, InfoBarSeverity severity)
        {
            StatusInfoBar.Message = message;
            StatusInfoBar.Severity = severity;
            StatusInfoBar.IsOpen = true;
        }
    }
}