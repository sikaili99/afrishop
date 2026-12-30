using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Common.Seo;
using Grand.Business.Core.Interfaces.Marketing.Courses;
using Grand.Business.Core.Interfaces.Storage;
using Grand.Domain.Catalog;
using Grand.Domain.Courses;
using Grand.Domain.Media;
using Grand.Domain.Permissions;
using Grand.Web.AdminShared.Interfaces;
using Grand.Web.AdminShared.Models.Courses;
using Grand.Web.Common.Controllers;
using Grand.Web.Common.Filters;
using Grand.Web.Common.Localization;
using Grand.Web.Common.Security.Authorization;
using Grand.Web.Vendor.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Grand.Web.Vendor.Controllers;

/// <summary>
///     The sections and lessons of a creator's course. The course belongs to the product that sells it: it is made
///     the first time the creator adds to it, and only buyers who paid for the product can open it
/// </summary>
[AutoValidateAntiforgeryToken]
[Area(Constants.AreaVendor)]
[AuthorizeVendor]
[AuthorizeMenu]
[PermissionAuthorize(PermissionSystemName.Products)]
public class CourseLessonController(
    IProductService productService,
    IProductCourseService productCourseService,
    ICourseService courseService,
    ICourseSubjectService subjectService,
    ICourseLessonService lessonService,
    ISeNameService seNameService,
    IDownloadService downloadService,
    IRequestTranslationService translationService,
    IAdminDataScope<Product> scope) : BaseVendorController
{
    private async Task<Product?> OwnCourseProduct(string? productId)
    {
        var product = await productService.GetProductById(productId, true);
        return product != null && product.CreatorKind.Profile().HasLessons && await scope.HasAccess(product)
            ? product
            : null;
    }

    private async Task<Course> CourseOf(Product product)
    {
        var course = await courseService.GetById(product.CourseId);
        if (course == null)
        {
            course = new Course {
                Name = product.Name,
                ShortDescription = product.ShortDescription,
                ProductId = product.Id,
                Published = true
            };
            course.SeName = await seNameService.ValidateSeName(course, null, course.Name, true);
            await courseService.Insert(course);
            await seNameService.SaveSeName(course);
            await productCourseService.UpdateCourseOnProduct(product.Id, course.Id);
            product.CourseId = course.Id;
        }
        else if (course.Name != product.Name || course.ShortDescription != product.ShortDescription)
        {
            course.Name = product.Name;
            course.ShortDescription = product.ShortDescription;
            await courseService.Update(course);
        }

        return course;
    }

    private IActionResult BackToLessons(string productId) => RedirectToAction(nameof(Index), new { productId });

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    public async Task<IActionResult> Index(string productId)
    {
        var product = await OwnCourseProduct(productId);
        if (product == null) return NotFound();
        var course = await CourseOf(product);
        ViewBag.Product = product;
        ViewBag.Lessons = (await lessonService.GetByCourseId(course.Id))
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).ToList();
        return View((await subjectService.GetByCourseId(course.Id)).OrderBy(x => x.DisplayOrder).ToList());
    }

    /// <summary>
    ///     A file of the lesson, kept only when it was uploaded for this product
    /// </summary>
    private async Task<string?> OwnedFile(string? downloadId, string? previous, string productId)
    {
        if (string.IsNullOrEmpty(downloadId) || downloadId == previous) return downloadId;
        var download = await downloadService.GetDownloadById(downloadId);
        return download is { DownloadType: DownloadType.Product } && download.ReferenceId == productId
            ? downloadId
            : previous;
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> AddSection(string productId, string? name)
    {
        var product = await OwnCourseProduct(productId);
        if (product == null) return NotFound();
        if (string.IsNullOrWhiteSpace(name))
        {
            Error(translationService.GetResource("Vendor.Creator.Course.SectionNameRequired"));
            return BackToLessons(productId);
        }

        var course = await CourseOf(product);
        var sections = await subjectService.GetByCourseId(course.Id);
        await subjectService.Insert(new CourseSubject {
            CourseId = course.Id,
            Name = name.Trim(),
            DisplayOrder = sections.Count == 0 ? 0 : sections.Max(x => x.DisplayOrder) + 1
        });
        return BackToLessons(productId);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> RenameSection(string productId, string sectionId, string? name)
    {
        var product = await OwnCourseProduct(productId);
        var section = await subjectService.GetById(sectionId);
        if (product == null || section == null || section.CourseId != product.CourseId) return NotFound();
        if (!string.IsNullOrWhiteSpace(name))
        {
            section.Name = name.Trim();
            await subjectService.Update(section);
        }

        return BackToLessons(productId);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> DeleteSection(string productId, string sectionId)
    {
        var product = await OwnCourseProduct(productId);
        var section = await subjectService.GetById(sectionId);
        if (product == null || section == null || section.CourseId != product.CourseId) return NotFound();
        if ((await lessonService.GetByCourseId(section.CourseId)).Any(x => x.SubjectId == section.Id))
            Error(translationService.GetResource("Vendor.Creator.Course.SectionNotEmpty"));
        else
            await subjectService.Delete(section);
        return BackToLessons(productId);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    public async Task<IActionResult> Lesson(string productId, string? id, string? subjectId)
    {
        var product = await OwnCourseProduct(productId);
        if (product == null) return NotFound();
        var course = await CourseOf(product);
        CourseLessonModel model;
        if (string.IsNullOrEmpty(id))
        {
            model = new CourseLessonModel { CourseId = course.Id, SubjectId = subjectId, Published = true };
        }
        else
        {
            var lesson = await lessonService.GetById(id);
            if (lesson == null || lesson.CourseId != course.Id) return NotFound();
            model = new CourseLessonModel {
                Id = lesson.Id,
                CourseId = course.Id,
                Name = lesson.Name,
                ShortDescription = lesson.ShortDescription,
                Description = lesson.Description,
                SubjectId = lesson.SubjectId,
                DisplayOrder = lesson.DisplayOrder,
                VideoFile = lesson.VideoFile,
                AttachmentId = lesson.AttachmentId,
                Published = lesson.Published
            };
        }

        return await LessonView(product, model);
    }

    private async Task<IActionResult> LessonView(Product product, CourseLessonModel model)
    {
        model.AvailableSubjects = (await subjectService.GetByCourseId(model.CourseId!))
            .OrderBy(x => x.DisplayOrder)
            .Select(x => new SelectListItem(x.Name, x.Id, x.Id == model.SubjectId))
            .ToList();
        ViewBag.ProductId = product.Id;
        ViewBag.ProductName = product.Name;
        return View("Lesson", model);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> Lesson(string productId, CourseLessonModel model)
    {
        var product = await OwnCourseProduct(productId);
        if (product == null) return NotFound();
        var course = await CourseOf(product);
        model.CourseId = course.Id;
        var section = await subjectService.GetById(model.SubjectId);
        if (section == null || section.CourseId != course.Id)
            ModelState.AddModelError(nameof(model.SubjectId),
                translationService.GetResource("Vendor.Creator.Course.ChooseSection"));
        ModelState.Remove(nameof(model.PictureId));
        if (!ModelState.IsValid) return await LessonView(product, model);

        var lesson = string.IsNullOrEmpty(model.Id) ? null : await lessonService.GetById(model.Id);
        if (!string.IsNullOrEmpty(model.Id) && (lesson == null || lesson.CourseId != course.Id)) return NotFound();

        var isNew = lesson == null;
        if (lesson == null)
        {
            var lessons = await lessonService.GetByCourseId(course.Id);
            lesson = new CourseLesson {
                CourseId = course.Id,
                DisplayOrder = lessons.Count == 0 ? 0 : lessons.Max(x => x.DisplayOrder) + 1
            };
        }

        lesson.Name = model.Name!.Trim();
        lesson.ShortDescription = model.ShortDescription;
        lesson.Description = model.Description;
        lesson.SubjectId = section!.Id;
        lesson.Published = model.Published;
        lesson.VideoFile = await OwnedFile(model.VideoFile, lesson.VideoFile, product.Id);
        lesson.AttachmentId = await OwnedFile(model.AttachmentId, lesson.AttachmentId, product.Id);

        if (isNew)
            await lessonService.Insert(lesson);
        else
            await lessonService.Update(lesson);

        Success(translationService.GetResource("Vendor.Creator.Course.LessonSaved"));
        return BackToLessons(productId);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> MoveLesson(string productId, string id, bool up)
    {
        var product = await OwnCourseProduct(productId);
        var lesson = await lessonService.GetById(id);
        if (product == null || lesson == null || lesson.CourseId != product.CourseId) return NotFound();

        var siblings = (await lessonService.GetByCourseId(lesson.CourseId))
            .Where(x => x.SubjectId == lesson.SubjectId)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .ToList();
        var index = siblings.FindIndex(x => x.Id == lesson.Id);
        var other = up ? index - 1 : index + 1;
        if (other >= 0 && other < siblings.Count)
        {
            (siblings[index], siblings[other]) = (siblings[other], siblings[index]);
            for (var i = 0; i < siblings.Count; i++)
                if (siblings[i].DisplayOrder != i)
                {
                    siblings[i].DisplayOrder = i;
                    await lessonService.Update(siblings[i]);
                }
        }

        return BackToLessons(productId);
    }

    [PermissionAuthorizeAction(PermissionActionName.Edit)]
    [HttpPost]
    public async Task<IActionResult> DeleteLesson(string productId, string id)
    {
        var product = await OwnCourseProduct(productId);
        var lesson = await lessonService.GetById(id);
        if (product == null || lesson == null || lesson.CourseId != product.CourseId) return NotFound();
        await lessonService.Delete(lesson);
        return BackToLessons(productId);
    }
}
