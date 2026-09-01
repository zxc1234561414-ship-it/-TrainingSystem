using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using TrainingSystem.Models;

namespace TrainingSystem.Controllers
{
    [Authorize(Roles = "教育訓練管理者,系統管理者")]
    public class QRCodeController : Controller
    {
        private readonly TrainingSystemContext _context;

        public QRCodeController(TrainingSystemContext context)
        {
            _context = context;
        }

        // GET: QRCode/Index/5
        public async Task<IActionResult> Index(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == id &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
            }

            // 手機掃描 QR Code 後要前往的網址測試用寫死同公司防火牆
            var checkInUrl =
           $"http://192.168.50.201:5247/CourseCheckIn/CheckIn?courseId={course.CourseId}";
            // QR Code 簽到網址
            // 依照管理者目前開啟網站的網址自動產生
            // 區網測試時會使用電腦的 IP
            // 正式部署後會使用正式網址或公開 IP
            //var checkInUrl = Url.Action(
            //    "CheckIn",
            //    "CourseCheckIn",
            //    new { courseId = course.CourseId },
            //    Request.Scheme);

            //if (checkInUrl == null)
            //{
            //    return BadRequest();
            //}

            // 建立 QR Code
            using var qrGenerator = new QRCodeGenerator();

            using var qrCodeData =
                qrGenerator.CreateQrCode(
                    checkInUrl,
                    QRCodeGenerator.ECCLevel.Q);

            var qrCode = new PngByteQRCode(qrCodeData);

            byte[] qrCodeImage =
                qrCode.GetGraphic(20);

            ViewBag.QrCodeImage =
                Convert.ToBase64String(qrCodeImage);

            ViewBag.CheckInUrl = checkInUrl;

            return View(course);
        }
    }
}