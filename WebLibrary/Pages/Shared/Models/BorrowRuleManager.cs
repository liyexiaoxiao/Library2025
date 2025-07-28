namespace WebLibrary.Pages.Shared.Models
{

    // Models/BorrowRuleManager.cs

    // 单个角色的借阅规则模型
    public class RoleBorrowRule
    {
        public string Role { get; set; } = string.Empty;
        public int BaseBorrowDays { get; set; } // 基础借阅天数
        public int MinDays { get; set; } // 最小天数限制（固定，不允许用户修改）
        public int MaxDays { get; set; } // 最大天数限制（固定，不允许用户修改）
        public int MaxBooks { get; set; } // 最大可借数量（固定）
        public int HighCreditThreshold { get; set; } // 高信用分阈值（可修改）
        public int LowCreditThreshold { get; set; } // 低信用分阈值（可修改）
        public int ExtraDays { get; set; } = 14; // 固定额外天数
        public int ExtraBooks { get; set; } = 1; // 固定额外本数

        // 验证基础天数是否在有效范围内
        public bool IsBaseDaysValid()
        {
            return BaseBorrowDays >= MinDays && BaseBorrowDays <= MaxDays;
        }
    }

    // 静态规则管理器（全局唯一）
    public static class BorrowRuleManager
    {
        // 线程安全锁（多用户并发修改时使用）
        private static readonly object _lock = new object();

        // 初始化各角色默认规则（确保所有属性赋值）
        public static RoleBorrowRule StudentRule { get; private set; } = new()
        {
            Role = "学生",
            BaseBorrowDays = 30,
            MinDays = 15,       // 固定最小值
            MaxDays = 60,       // 固定最大值
            MaxBooks = 3,       // 固定最大本数
            HighCreditThreshold = 80,
            LowCreditThreshold = 30
        };

        public static RoleBorrowRule AdminRule { get; private set; } = new()
        {
            Role = "图书馆管理员",
            BaseBorrowDays = 60,
            MinDays = 30,
            MaxDays = 90,
            MaxBooks = 7,
            HighCreditThreshold = 80,
            LowCreditThreshold = 30
        };

        public static RoleBorrowRule StaffRule { get; private set; } = new()
        {
            Role = "其他教职工",
            BaseBorrowDays = 45,
            MinDays = 15,
            MaxDays = 90,
            MaxBooks = 5,
            HighCreditThreshold = 80,
            LowCreditThreshold = 30
        };

        // 更新规则（仅允许修改可配置项，保留固定值）
        public static void UpdateRule(RoleBorrowRule updatedRule)
        {
            if (updatedRule == null)
                throw new ArgumentNullException(nameof(updatedRule), "更新的规则不能为空");

            lock (_lock) // 确保多线程安全
            {
                Console.WriteLine($"开始更新规则：{updatedRule.Role}，基础天数：{updatedRule.BaseBorrowDays}");

                switch (updatedRule.Role)
                {
                    case "学生":
                        // 保留固定值（MinDays/MaxDays/MaxBooks等），仅更新可配置项
                        StudentRule = new RoleBorrowRule
                        {
                            Role = "学生",
                            MinDays = 15, // 强制保留固定值
                            MaxDays = 60,
                            MaxBooks = 3,
                            // 更新用户可配置项
                            BaseBorrowDays = updatedRule.BaseBorrowDays,
                            HighCreditThreshold = updatedRule.HighCreditThreshold,
                            LowCreditThreshold = updatedRule.LowCreditThreshold,
                            ExtraDays = 14, // 固定值
                            ExtraBooks = 1  // 固定值
                        };
                        break;

                    case "图书馆管理员":
                        AdminRule = new RoleBorrowRule
                        {
                            Role = "图书馆管理员",
                            MinDays = 30, // 强制保留固定值
                            MaxDays = 90,
                            MaxBooks = 7,
                            // 更新用户可配置项
                            BaseBorrowDays = updatedRule.BaseBorrowDays,
                            HighCreditThreshold = updatedRule.HighCreditThreshold,
                            LowCreditThreshold = updatedRule.LowCreditThreshold,
                            ExtraDays = 14,
                            ExtraBooks = 1
                        };
                        break;

                    case "其他教职工":
                        StaffRule = new RoleBorrowRule
                        {
                            Role = "其他教职工",
                            MinDays = 15, // 强制保留固定值
                            MaxDays = 90,
                            MaxBooks = 5,
                            // 更新用户可配置项
                            BaseBorrowDays = updatedRule.BaseBorrowDays,
                            HighCreditThreshold = updatedRule.HighCreditThreshold,
                            LowCreditThreshold = updatedRule.LowCreditThreshold,
                            ExtraDays = 14,
                            ExtraBooks = 1
                        };
                        break;

                    default:
                        throw new ArgumentException($"未知角色：{updatedRule.Role}");
                }

                Console.WriteLine($"规则更新成功：{updatedRule.Role}，新基础天数：{GetRuleByRole(updatedRule.Role).BaseBorrowDays}");
            }
        }

        // 根据角色获取当前规则（方便外部调用）
        public static RoleBorrowRule GetRuleByRole(string role)
        {
            return role switch
            {
                "学生" => StudentRule,
                "图书馆管理员" => AdminRule,
                "其他教职工" => StaffRule,
                _ => throw new ArgumentException($"未知角色：{role}")
            };
        }
    }
}


