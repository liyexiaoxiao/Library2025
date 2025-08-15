using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using WebLibrary.Pages.Shared.Utils;  // NotificationService

namespace WebLibrary.Pages.Admin
{
    public class NotificationManagementModel : PageModel
    {
        public List<string> Roles { get; } = new() { "ѧ��", "ͼ��ݹ���Ա", "������ְ��" };

        [BindProperty] public string TargetType { get; set; } = "All"; // All/Role/User
        [BindProperty] public string? Role { get; set; }               // 角色
        [BindProperty] public string? UserId { get; set; }             // 指定用户ID
        [BindProperty] public new string Content { get; set; } = "";       // 通知内容
        [BindProperty] public string ReceiverName { get; set; } = "";
           


        private readonly NotificationService _notificationService;
        private readonly IConfiguration _config;
        public NotificationManagementModel(IConfiguration config, NotificationService notificationService)
        {
            _notificationService = notificationService;
            _config = config;
        }

        public void OnGet()
        {
            // nothing
        }
        private string? FindUserIdByName(string name, string role)
        {
            string? userId = null;
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT USER_ID FROM USERS WHERE USER_NAME = :name AND USER_TYPE = :role";
            cmd.Parameters.Add("name", name);
            cmd.Parameters.Add("role", role);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                userId = reader.GetString(0);
            }
            return userId;
        }

        public IActionResult OnPost()
        {
            if (string.IsNullOrWhiteSpace(Content))
            {
                TempData["Message"] = "����д֪ͨ����";
                return Page();
            }
            var senderId = User.FindFirst("UserId")?.Value;// ��ȡ��ǰ����ԱID
            switch (TargetType)
            {
                case "All":
                    _notificationService.SendToAll(Content,senderId,ReceiverName);
                    TempData["Message"] = "�ѷ��͸������û���";
                    break;

                case "Role":
                    if (string.IsNullOrEmpty(Role))
                    {
                        TempData["Message"] = "��ѡ��һ����ɫ��";
                    }
                    else
                    {
                        _notificationService.SendToRole(Role, Content,senderId,ReceiverName);
                        TempData["Message"] = $"�ѷ��͸���ɫ��{Role}����";
                    }
                    break;

                //case "User":
                // Role ��Ҫͨ�������󶨣�����Ϊ null��ȷ������ֵ
                /*
                if (!string.IsNullOrEmpty(Role) && !string.IsNullOrEmpty(UserId))
                {
                    _notificationService.SendToUser(roleCn: Role, userId: UserId, content: Content,senderId);
                }
                else
                {
                    TempData["Message"] = "����д��ɫ���û�ID��";
                }
                break;



                // ����ʱͨ�������� ID
                if (!string.IsNullOrWhiteSpace(UserId))
                {
                    var resolvedUserId = FindUserIdByName(ReceiverName, Role);
                    if (resolvedUserId == null)
                    {
                        TempData["ErrorMessage"] = "�Ҳ����ý����ߣ���ȷ���������ɫ��ȷ��";
                        return Page();
                    }

                    _notificationService.SendToUser(
                        roleCn: Role,
                        userId: resolvedUserId,
                        content: Content,
                        senderId: senderId!,
                        receiverName: ReceiverName
                    );
                    Console.WriteLine($"User ID: {resolvedUserId}");
                }*/
                case "User":
                    if (string.IsNullOrWhiteSpace(ReceiverName))
                    {
                        TempData["ErrorMessage"] = "����д������������";
                        return Page();
                    }
                    var resolvedUserId = FindUserIdByName(ReceiverName, Role!);
                    if (resolvedUserId == null)
                    {
                        TempData["ErrorMessage"] = "�Ҳ����ý����ߣ���ȷ���������ɫ��ȷ��";
                        return Page();
                    }
                    _notificationService.SendToUser(
                        roleCn: Role!,
                        userId: resolvedUserId,
                        content: Content,
                        senderId: senderId!,
                        receiverName: ReceiverName
                    );
                    TempData["Message"] = $"�ѷ��͸��û���{ReceiverName}����";
                    break;


                    

                default:
                    TempData["Message"] = "δ֪�Ľ������͡�";
                    break;
            }

            return RedirectToPage();
        }

       
    }
}
