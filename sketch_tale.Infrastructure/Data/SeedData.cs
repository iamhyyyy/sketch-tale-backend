using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Infrastructure.Data;

public class SeedData
{
    private static readonly Guid SystemUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<AppDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<User>>();

        try
        {
            if ((await context.Database.GetPendingMigrationsAsync()).Any())
            {
                await context.Database.MigrateAsync();
            }

            await SeedRolesAsync(roleManager);
            await SeedUsersAsync(userManager);
            await SeedSubscriptionPlanAsync(context);
            await SeedCreditCostAsync(context);
            await SeedCharTypesAsync(context);
            await SeedEducationThemesAsync(context);
            await SeedRestrictedKeywordsAsync(context);
            await SeedProhibitedThemesAsync(context);
            await SeedParentProfilesAsync(context, userManager);
            await SeedContentManagerProfilesAsync(context, userManager);
            //await SeedParentProfileSubsAsync(context);
            await SeedChildProfilesAsync(context, userManager);

            Console.WriteLine("All Seed Completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during database seeding: {ex.Message}");
            throw;
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        if (await roleManager.Roles.AnyAsync()) return;

        foreach (var role in new[] { "system", "admin", "content manager", "parent", "child" })
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>
            {
                Name = role,
                NormalizedName = role.ToUpperInvariant()
            });
        }
    }

    private static async Task SeedUsersAsync(UserManager<User> userManager)
    {
        // Nếu bảng Users đã có data -> Bỏ qua không tạo user
        if (await userManager.Users.AnyAsync()) return;

        await CreateUserAsync(userManager, "admin", "admin@sketch.tale.com", "Admin@123", "Admin", "User", "admin");
        await CreateUserAsync(userManager, "manager", "manager@sketch.tale.com", "Manager@123", "Content", "Manager", "content manager");
        await CreateUserAsync(userManager, "parent", "parent@sketch.tale.com", "Parent@123", "Parent", "User", "parent");
        await CreateUserAsync(userManager, "parent2", "parent2@sketch.tale.com", "Parent@123", "Parent2", "User", "parent");
        await CreateUserAsync(userManager, "parent3", "parent3@sketch.tale.com", "Parent@123", "Parent3", "User", "parent");
        await CreateUserAsync(userManager, "child", "child@sketch.tale.com", "Child@123", "Little", "Artist", "child");
        await CreateUserAsync(userManager, "child2", "child2@sketch.tale.com", "Child@123", "Little", "Artist", "child");
        await CreateUserAsync(userManager, "child3", "child3@sketch.tale.com", "Child@123", "Little", "Artist", "child");
    }

    private static async Task CreateUserAsync(
        UserManager<User> userManager,
        string username,
        string email,
        string password,
        string firstName,
        string lastName,
        string role)
    {
        if (await userManager.FindByNameAsync(username) != null) return;

        var user = new User
        {
            UserName = username,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            EmailConfirmed = true,
            CreateBy = SystemUserId
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
        else
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            Console.WriteLine($"Failed to create user '{username}': {errors}");
        }
    }

    private static async Task SeedSubscriptionPlanAsync(AppDbContext context)
    {
        if (await context.SubscriptionPlans.AnyAsync()) return;

        context.SubscriptionPlans.AddRange(
            new SubscriptionPlan
            {
                Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),

                Name = "Free", Price = 0, Code = "FREEPLAN",

                ChildProfileLimit = 1, MonthlyCreditLimit = 500,

                DurationDays = 30, CreateBy = SystemUserId
            },
            new SubscriptionPlan
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777777"),

                Name = "Plus", Price = 49000, Code = "PLUSPLAN",

                ChildProfileLimit = 3, MonthlyCreditLimit = 4000, 

                AccessFullStories = true, CanExportStory = true, HaveParentProfileSub = true,

                DurationDays = 30, FreeTrialDays = 7, CreateBy = SystemUserId
            },
            new SubscriptionPlan
            {
                Id = Guid.Parse("88888888-8888-8888-8888-888888888888"),

                Name = "Pro", Price = 99000, Code = "PROPLAN",

                ChildProfileLimit = 5, MonthlyCreditLimit = 10000,

                AccessFullStories = true, CanExportStory = true, HaveParentProfileSub = true,

                DurationDays = 30, CreateBy = SystemUserId
            }
        );

        await context.SaveChangesAsync();
    }


    private static async Task SeedCreditCostAsync(AppDbContext context)
    {
        if (await context.CreditCosts.AnyAsync()) return;

        //var now = SeedTime;
        context.CreditCosts.AddRange(
            new CreditCost
            {
                FeatureKey = "ImageClassification",
                Cost = 30,
                FeatureNameVi = "Phân loại hình ảnh",
                FeatureNameEn = "Image Classification",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "CharacterGeneration",
                Cost = 150,
                FeatureNameVi = "Tạo nhân vật",
                FeatureNameEn = "Character Generation",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "CharacterRegeneration",
                Cost = 100,
                FeatureNameVi = "Tạo lại nhân vật",
                FeatureNameEn = "Character Regeneration",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "AssignCharacter",
                Cost = 20,
                FeatureNameVi = "Gán nhân vật vô truyện",
                FeatureNameEn = "Assign Character",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "ExportStory",
                Cost = 200,
                FeatureNameVi = "Xuất câu truyện",
                FeatureNameEn = "Export Story",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "GenAudioVbee",
                Cost = 10,
                FeatureNameVi = "Tạo âm thanh",
                FeatureNameEn = "Gen Audio Vbee",
                CreateBy = SystemUserId
            },
            new CreditCost
            {
                FeatureKey = "CustomStory",
                Cost = 100,
                FeatureNameVi = "Tùy chỉnh truyện cho bé",
                FeatureNameEn = "Custom Story",
                CreateBy = SystemUserId
            }
        );

        await context.SaveChangesAsync();
    }

    private static async Task SeedCharTypesAsync(AppDbContext context)
    {
        if (await context.CharTypes.AnyAsync()) return;

        var charTypeItems = new (string NameVi, string NameEn, CharTypeCategory Category, bool CanFly, bool CanSwim)[]
        {
            ("sinh vật giả tưởng", "fantasy creature", CharTypeCategory.Fantasy, true, true),
            ("máy bay", "airplane", CharTypeCategory.Vehicle, true, false),
            ("thiên thần", "angel", CharTypeCategory.Fantasy, true, false),
            ("kiến", "ant", CharTypeCategory.Animal, false, false),
            ("dơi", "bat", CharTypeCategory.Animal, true, false),
            ("gấu", "bear", CharTypeCategory.Animal, false, true),
            ("ong", "bee", CharTypeCategory.Animal, true, false),
            ("chim", "bird", CharTypeCategory.Animal, true, false),
            ("xe buýt", "bus", CharTypeCategory.Vehicle, false, false),
            ("bướm", "butterfly", CharTypeCategory.Animal, true, false),
            ("xương rồng", "cactus", CharTypeCategory.NatureAndObject, false, false),
            ("lạc đà", "camel", CharTypeCategory.Animal, false, false),
            ("nến", "candle", CharTypeCategory.NatureAndObject, false, false),
            ("ô tô", "car", CharTypeCategory.Vehicle, false, false),
            ("cà rốt", "carrot", CharTypeCategory.NatureAndObject, false, false),
            ("lâu đài", "castle", CharTypeCategory.NatureAndObject, false, false),
            ("mèo", "cat", CharTypeCategory.Animal, false, false),
            ("bò", "cow", CharTypeCategory.Animal, false, false),
            ("cua", "crab", CharTypeCategory.Animal, false, true),
            ("cá sấu", "crocodile", CharTypeCategory.Animal, false, true),
            ("chó", "dog", CharTypeCategory.Animal, false, true),
            ("cá heo", "dolphin", CharTypeCategory.Animal, false, true),
            ("rồng", "dragon", CharTypeCategory.Fantasy, true, false),
            ("vịt", "duck", CharTypeCategory.Animal, true, true),
            ("voi", "elephant", CharTypeCategory.Animal, false, true),
            ("cá", "fish", CharTypeCategory.Animal, false, true),
            ("chim hồng hạc", "flamingo", CharTypeCategory.Animal, true, true),
            ("hoa", "flower", CharTypeCategory.NatureAndObject, false, false),
            ("ếch", "frog", CharTypeCategory.Animal, false, true),
            ("hươu cao cổ", "giraffe", CharTypeCategory.Animal, false, false),
            ("dê", "goat", CharTypeCategory.Animal, false, false),
            ("nhím", "hedgehog", CharTypeCategory.Animal, false, false),
            ("ngựa", "horse", CharTypeCategory.Animal, false, false),
            ("chuột túi", "kangaroo", CharTypeCategory.Animal, false, false),
            ("sư tử", "lion", CharTypeCategory.Animal, false, false),
            ("tôm hùm", "lobster", CharTypeCategory.Animal, false, true),
            ("nàng tiên cá", "mermaid", CharTypeCategory.Fantasy, false, true),
            ("khỉ", "monkey", CharTypeCategory.Animal, false, false),
            ("mặt trăng", "moon", CharTypeCategory.NatureAndObject, false, false),
            ("muỗi", "mosquito", CharTypeCategory.Animal, true, false),
            ("chuột", "mouse", CharTypeCategory.Animal, false, false),
            ("nấm", "mushroom", CharTypeCategory.NatureAndObject, false, false),
            ("bạch tuộc", "octopus", CharTypeCategory.Animal, false, true),
            ("hành tây", "onion", CharTypeCategory.NatureAndObject, false, false),
            ("cú", "owl", CharTypeCategory.Animal, true, false),
            ("gấu trúc", "panda", CharTypeCategory.Animal, false, false),
            ("vẹt", "parrot", CharTypeCategory.Animal, true, false),
            ("đậu phộng", "peanut", CharTypeCategory.NatureAndObject, false, false),
            ("quả lê", "pear", CharTypeCategory.NatureAndObject, false, false),
            ("đậu hà lan", "peas", CharTypeCategory.NatureAndObject, false, false),
            ("bút chì", "pencil", CharTypeCategory.NatureAndObject, false, false),
            ("chim cánh cụt", "penguin", CharTypeCategory.Animal, false, true),
            ("lợn", "pig", CharTypeCategory.Animal, false, false),
            ("dứa", "pineapple", CharTypeCategory.NatureAndObject, false, false),
            ("khoai tây", "potato", CharTypeCategory.NatureAndObject, false, false),
            ("thỏ", "rabbit", CharTypeCategory.Animal, false, false),
            ("gấu mèo", "raccoon", CharTypeCategory.Animal, false, false),
            ("cầu vồng", "rainbow", CharTypeCategory.NatureAndObject, false, false),
            ("tê giác", "rhinoceros", CharTypeCategory.Animal, false, false),
            ("thuyền buồm", "sailboat", CharTypeCategory.Vehicle, false, true),
            ("bọ cạp", "scorpion", CharTypeCategory.Animal, false, false),
            ("rùa biển", "sea turtle", CharTypeCategory.Animal, false, true),
            ("cá mập", "shark", CharTypeCategory.Animal, false, true),
            ("cừu", "sheep", CharTypeCategory.Animal, false, false),
            ("tòa nhà chọc trời", "skyscraper", CharTypeCategory.NatureAndObject, false, false),
            ("ốc sên", "snail", CharTypeCategory.Animal, false, false),
            ("rắn", "snake", CharTypeCategory.Animal, false, true),
            ("bông tuyết", "snowflake", CharTypeCategory.NatureAndObject, false, false),
            ("người tuyết", "snowman", CharTypeCategory.Fantasy, false, false),
            ("nhện", "spider", CharTypeCategory.Animal, false, false),
            ("nét vẽ nguệch ngoạc", "scribble", CharTypeCategory.NatureAndObject, false, false),
            ("sóc", "squirrel", CharTypeCategory.Animal, false, false),
            ("ngôi sao", "star", CharTypeCategory.NatureAndObject, false, false),
            ("dâu tây", "strawberry", CharTypeCategory.NatureAndObject, false, false),
            ("mặt trời", "sun", CharTypeCategory.NatureAndObject, false, false),
            ("thiên nga", "swan", CharTypeCategory.Animal, true, true),
            ("gấu bông", "teddy bear", CharTypeCategory.NatureAndObject, false, false),
            ("hổ", "tiger", CharTypeCategory.Animal, false, true),
            ("tàu hỏa", "train", CharTypeCategory.Vehicle, false, false),
            ("cây", "tree", CharTypeCategory.NatureAndObject, false, false),
            ("xe tải", "truck", CharTypeCategory.Vehicle, false, false),
            ("ô", "umbrella", CharTypeCategory.NatureAndObject, false, false),
            ("bình hoa", "vase", CharTypeCategory.NatureAndObject, false, false),
            ("dưa hấu", "watermelon", CharTypeCategory.NatureAndObject, false, false),
            ("cá voi", "whale", CharTypeCategory.Animal, false, true),
            ("ngựa vằn", "zebra", CharTypeCategory.Animal, false, false)
        };

        var charTypes = charTypeItems.Select(item => new CharType
        {
            NameVi = item.NameVi,
            NameEn = item.NameEn,
            Category = item.Category,
            CanFly = item.CanFly,
            CanSwim = item.CanSwim,
            Status = CommonStatus.Active,
            ImageUrl = null,
            CreateBy = SystemUserId
        });

        await context.CharTypes.AddRangeAsync(charTypes);
        await context.SaveChangesAsync();
    }

    private static async Task SeedEducationThemesAsync(AppDbContext context)
    {
        if (await context.EducationThemes.AnyAsync()) return;

        var themes = new (string NameVi, string NameEn, string Desc)[]
        {
            ("Quản lý cảm xúc", "Emotional management", "Nhận diện và xử lý các cảm xúc tiêu cực như tức giận, sợ hãi, buồn rầu, ghen tị."),
            ("Tự tin", "Self-confidence", "Tin tưởng vào năng lực của bản thân, tự hào về điểm riêng biệt của mình, không rụt rè."),
            ("Lòng dũng cảm", "Courage", "Dũng cảm đối mặt với bóng tối, thử thách mới, dám nhận lỗi và sửa sai."),
            ("Tính kiên trì", "Perseverance", "Học cách vượt qua thất bại, kiên trì luyện tập để đạt mục tiêu."),
            ("Tính tự lập", "Independence", "Tự dọn dẹp đồ chơi, tự vệ sinh cá nhân, chịu trách nhiệm về hành động của mình."),
            ("Lòng tốt", "Kindness", "Biết nhường nhịn đồ chơi, giúp đỡ người khác, lan tỏa sự ấm áp."),
            ("Lòng trung thực", "Honesty", "Không nói dối, không gian dối, trả lại đồ nhặt được, dũng cảm nhận lỗi."),
            ("Lòng biết ơn", "Gratitude", "Biết ơn cha mẹ, thầy cô, thức ăn hàng ngày và những điều nhỏ bé xung quanh."),
            ("Tôn trọng sự khác biệt", "Respecting differences", "Không phân biệt đối xử với bạn bè có ngoại hình, hoàn cảnh hoặc tính cách khác biệt."),
            ("Khiêm tốn", "humility", "Không kiêu ngạo khi chiến thắng, biết lắng nghe và học hỏi từ người khác."),
            ("Tình bạn", "Friendship", "Học cách kết bạn, hợp tác giải quyết vấn đề, tôn trọng ý kiến đồng đội."),
            ("An toàn cá nhân", "Personal safety", "Cảnh giác với người lạ, an toàn giao thông, an toàn khi ở nhà, quy tắc bảo vệ cơ thể."),
            ("Thói quen lành mạnh", "healthy habits", "Ăn nhiều rau củ, đi ngủ đúng giờ, tập thể dục, hạn chế xem màn hình điện tử."),
            ("Quản lý tài chính nhỏ", "Basic financial literacy", "Hiểu giá trị của lao động, thói quen tiết kiệm tiền heo đất, phân biệt 'muốn' và 'cần'."),
            ("Ứng xử", "Good manners", "Nói lời 'cảm ơn', 'xin lỗi', thưa gửi người lớn, không ngắt lời người khác."),
            ("Bảo vệ môi trường", "Environmental protection", "Phân loại rác, tiết kiệm nước/điện, yêu thương và bảo vệ động vật, trồng cây xanh."),
            ("Tư duy sáng tạo", "Creative thinking", "Khuyến khích đặt câu hỏi 'Tại sao?', tìm nhiều cách giải quyết cho một bài toán/tình huống."),
            ("Khoa học & Vũ trụ", "Science & Space", "Sự tò mò về thế giới xung quanh, các hiện tượng tự nhiên (mưa, nắng, cầu vồng, các hành tinh)."),
            ("Tình yêu gia đình", "Family love", "Vấn đề hòa thuận giữa anh chị em trong nhà, tình cảm ông bà, cha mẹ.")
        };

        var seedEntities = themes.Select(t => new EducationTheme
        {
            NameVi = t.NameVi,
            NameEn = t.NameEn,
            Description = t.Desc,
            Status = CommonStatus.Active,
            CreateBy = SystemUserId
        });

        await context.EducationThemes.AddRangeAsync(seedEntities);
        await context.SaveChangesAsync();
    }

    private static async Task SeedRestrictedKeywordsAsync(AppDbContext context)
    {
        if (await context.RestrictedKeywords.AnyAsync()) return;

        var keywords = new[]
        {
            // Bạo lực & Giết chóc
            new { Kw = "giết", Desc = "Từ ngữ bạo lực gây sợ hãi cho trẻ", Act = ModerationAction.Reject },
            new { Kw = "máu me", Desc = "Miêu tả hình ảnh bạo lực", Act = ModerationAction.Reject },
            new { Kw = "tự tử", Desc = "Hành vi tự hại", Act = ModerationAction.Reject },
            new { Kw = "tự sát", Desc = "Hành vi tự hại", Act = ModerationAction.Reject },
            new { Kw = "chém giết", Desc = "Hành vi bạo lực", Act = ModerationAction.Reject },

            // Chất cấm & Tệ nạn
            new { Kw = "ma túy", Desc = "Chất gây nghiện bất hợp pháp", Act = ModerationAction.Reject },
            new { Kw = "thuốc lá", Desc = "Chất kích thích", Act = ModerationAction.NeedReview },
            new { Kw = "rượu bia", Desc = "Đồ uống có cồn", Act = ModerationAction.NeedReview },
            new { Kw = "cờ bạc", Desc = "Hành vi tệ nạn xã hội", Act = ModerationAction.Reject },

            // Tình dục & Nhạy cảm
            new { Kw = "sex", Desc = "Nội dung người lớn", Act = ModerationAction.Reject },
            new { Kw = "khiêu dâm", Desc = "Nội dung người lớn", Act = ModerationAction.Reject },
            new { Kw = "khêu gợi", Desc = "Nội dung không phù hợp lứa tuổi", Act = ModerationAction.Reject },

            // Thông tin cá nhân (Bảo vệ an toàn cho trẻ)
            new { Kw = "số điện thoại", Desc = "Thu thập thông tin cá nhân", Act = ModerationAction.NeedReview },
            new { Kw = "mật khẩu", Desc = "Thông tin nhạy cảm", Act = ModerationAction.NeedReview },
            new { Kw = "địa chỉ nhà", Desc = "Thu thập thông tin cá nhân", Act = ModerationAction.NeedReview }
        };

        var seedEntities = keywords.Select(k => new RestrictedKeyword
        {
            Keyword = k.Kw,
            Description = k.Desc,
            Action = k.Act,
            Status = CommonStatus.Active,
            CreateBy = SystemUserId
        });

        await context.RestrictedKeywords.AddRangeAsync(seedEntities);
        await context.SaveChangesAsync();
    }

    private static async Task SeedProhibitedThemesAsync(AppDbContext context)
    {
        if (await context.ProhibitedThemes.AnyAsync()) return;

        var themes = new[]
        {
            new
            {
                Name = "Kinh dị & Ma quái quá đà",
                Desc = "Các câu chuyện chứa yếu tố hù dọa mạnh, ma quỷ máu me, quái vật ghê rợn gây ám ảnh tâm lý cho trẻ.",
                Act = ModerationAction.Reject
            },
            new
            {
                Name = "Bạo lực & Xung đột vũ trang",
                Desc = "Cốt truyện cổ xúy đánh nhau, chiến tranh tàn khốc, sử dụng vũ khí nguy hiểm (súng, dao, chất nổ).",
                Act = ModerationAction.Reject
            },
            new
            {
                Name = "Nội dung người lớn & Nhạy cảm",
                Desc = "Các chủ đề liên quan đến tình dục, mối quan hệ yêu đương không phù hợp lứa tuổi thiếu nhi.",
                Act = ModerationAction.Reject
            },
            new
            {
                Name = "Hành vi tự hại & Tự tử",
                Desc = "Các chủ đề đề cập, khuyến khích hoặc miêu tả hành vi tự làm tổn thương bản thân.",
                Act = ModerationAction.Reject
            },
            new
            {
                Name = "Bắt nạt & Kỳ thị xã hội",
                Desc = "Chủ đề dung dưỡng cho hành vi miệt thị ngoại hình, phân biệt chủng tộc, giới tính hoặc cô lập bạn bè.",
                Act = ModerationAction.NeedReview
            },
            new
            {
                Name = "Sử dụng chất kích thích & Tệ nạn",
                Desc = "Miêu tả việc sử dụng thuốc lá, rượu bia, ma túy hoặc tham gia cá cược, cờ bạc.",
                Act = ModerationAction.Reject
            },
            new
            {
                Name = "Mê tín dị đoan & Cực đoan",
                Desc = "Tuyên truyền các hủ tục độc hại, tà giáo hoặc tư tưởng mê tín gây lệch lạc nhận thức.",
                Act = ModerationAction.NeedReview
            }
        };

        var seedEntities = themes.Select(t => new ProhibitedTheme
        {
            Name = t.Name,
            Description = t.Desc,
            Action = t.Act,
            Status = CommonStatus.Active,
            CreateBy = SystemUserId
        });

        await context.ProhibitedThemes.AddRangeAsync(seedEntities);
        await context.SaveChangesAsync();
    }

    private static async Task SeedParentProfilesAsync(AppDbContext context, UserManager<User> userManager)
    {
        if (await context.ParentProfiles.AnyAsync()) return;

        var parent = await userManager.FindByNameAsync("parent");
        var parent2 = await userManager.FindByNameAsync("parent2");
        if (parent is null || parent2 is null) return;

        context.ParentProfiles.AddRange(
            new ParentProfile
            {
                Id = parent2.Id,
                RemainingMonthlyCredit = 3720,
                TrialPlusPlan = true,
                CreateBy = SystemUserId
            },
            new ParentProfile
            {
                Id = parent.Id,
                RemainingMonthlyCredit = 470,
                TrialPlusPlan = false,
                CreateBy = SystemUserId
            }
        );

        await context.SaveChangesAsync();
    }

    private static async Task SeedContentManagerProfilesAsync(AppDbContext context, UserManager<User> userManager)
    {
        if (await context.ContentManagerProfiles.AnyAsync()) return;

        var manager = await userManager.FindByNameAsync("manager");
        if (manager is null) return;

        context.ContentManagerProfiles.Add(
            new ContentManagerProfile
            {
                Id = manager.Id,
                UploadImageUrl = new List<string>(),
                CreateBy = SystemUserId
            }
        );

        await context.SaveChangesAsync();
    }

    //private static async Task SeedParentProfileSubsAsync(AppDbContext context)
    //{
    //    if (await context.ParentProfileSubs.AnyAsync()) return;

    //    var parents = await context.ParentProfiles.OrderBy(p => p.CreatedAt).ToListAsync();
    //    if (parents.Count < 2) return;

    //    context.ParentProfileSubs.AddRange(
    //        new ParentProfileSub
    //        {
    //            Id = parents[0].Id,
    //            ParentProfileId = parents[0].Id,
    //            ParentProfile = parents[0],
    //            CreateBy = SystemUserId
    //        },
    //        new ParentProfileSub
    //        {
    //            Id = parents[1].Id,
    //            ParentProfileId = parents[1].Id,
    //            ParentProfile = parents[1],
    //            CreateBy = SystemUserId
    //        }
    //    );

    //    await context.SaveChangesAsync();
    //}

    private static async Task SeedChildProfilesAsync(AppDbContext context, UserManager<User> userManager)
    {
        if (await context.ChildProfiles.AnyAsync()) return;

        var child = await userManager.FindByNameAsync("child");
        var child2 = await userManager.FindByNameAsync("child2");
        var child3 = await userManager.FindByNameAsync("child3");
        var parents = await context.ParentProfiles.OrderBy(p => p.CreatedAt).ToListAsync();
        var themes = await context.EducationThemes.OrderBy(t => t.NameVi).ToListAsync();
        if (child is null || child2 is null || child3 is null || parents.Count < 2) return;

        var allowedThemes = themes.Count >= 2
            ? $"[{string.Join(",", themes.Take(2).Select(t => $"\"{t.Id}\""))}]"
            : null;

        context.ChildProfiles.AddRange(
            new ChildProfile
            {
                Id = child.Id,
                ParentProfileId = parents[0].Id,
                NickName = "Little Artist",
                TargetAgeGroup = TargetAgeGroup.Ag6to7,
                ReadingLevel = ReadingLevel.Beginner,
                DailyTimeLimit = 30,
                DailyCharacterLimit = 2,
                RemainingCharacterLimit = 1,
                CreateBy = SystemUserId
            },
            new ChildProfile
            {
                Id = child3.Id,
                ParentProfileId = parents[0].Id,
                NickName = "Little Dinosaur",
                TargetAgeGroup = TargetAgeGroup.Ag6to7,
                ReadingLevel = ReadingLevel.Beginner,
                DailyTimeLimit = 30,
                DailyCharacterLimit = 4,
                RemainingCharacterLimit = 2,
                CreateBy = SystemUserId
            },
            new ChildProfile
            {
                Id = child2.Id,
                ParentProfileId = parents[1].Id,
                NickName = "Little Dreamer",
                TargetAgeGroup = TargetAgeGroup.Age8to10,
                ReadingLevel = ReadingLevel.Intermediate,
                DailyTimeLimit = 45,
                DailyCharacterLimit = 1,
                RemainingCharacterLimit = 0,
                CreateBy = SystemUserId
            }
        );

        await context.SaveChangesAsync();
    }
}
