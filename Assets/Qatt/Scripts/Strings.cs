// Every word the player sees, in Arabic. Scripts and the scene builder read from here,
// so there is one place to proofread and no English fallback anywhere in the game.
public static class Strings
{
    // ---------- Character names (dialog speakers) ----------
    public const string Rafeef = "رفيف";
    public const string Hamdan = "حمدان";
    public const string Saeed = "العم سعيد";
    public const string Grandmother = "الجدة فاطمة";
    public const string Baboon = "البابون";

    // ---------- Items and colors ----------
    public static string ItemName(ItemId id)
    {
        switch (id)
        {
            case ItemId.Branch: return "غصن";
            case ItemId.Gum: return "صمغ";
            case ItemId.Water: return "ماء";
            case ItemId.Ochre: return "مغرة";
            case ItemId.Charcoal: return "فحم";
            case ItemId.Turmeric: return "كركم";
            case ItemId.Indigo: return "نيلي";
            case ItemId.Alfalfa: return "برسيم";
            case ItemId.Key: return "مفتاح";
            default: return "";
        }
    }

    public static string ItemDescription(ItemId id)
    {
        switch (id)
        {
            case ItemId.Branch: return "غصن عرعر طويل وقوي.";
            case ItemId.Gum: return "صمغ أكاسيا لزج يثبّت اللون على الجدار.";
            case ItemId.Water: return "جرة فخار فيها ماء عذب.";
            case ItemId.Ochre: return "تراب أحمر من السودة.";
            case ItemId.Charcoal: return "فحم من نار مخيم قديمة.";
            case ItemId.Turmeric: return "مسحوق كركم أصفر زاهٍ.";
            case ItemId.Indigo: return "صبغة نيلية من دكان العم سعيد.";
            case ItemId.Alfalfa: return "أوراق برسيم خضراء طازجة.";
            case ItemId.Key: return "مفتاح دكان العم سعيد الضائع.";
            default: return "";
        }
    }

    public static string ColorName(PigmentColor c)
    {
        switch (c)
        {
            case PigmentColor.Red: return "الأحمر";
            case PigmentColor.Black: return "الأسود";
            case PigmentColor.Yellow: return "الأصفر";
            case PigmentColor.Blue: return "الأزرق";
            default: return "الأخضر";
        }
    }

    public static string ColorMade(PigmentColor c) => "صنعتُ اللون " + ColorName(c) + "!";
    public static string LevelLabel(int n) => "المرحلة " + n;
    public static string ColorCount(int n) => n + " من 5";

    // ---------- Messages shown by game logic ----------
    public const string PathBlocked = "شيء ما يسد الطريق.";
    public const string PickedUp = "أخذتُه ووضعته في حقيبتي.";
    public const string LitterCollected = "وضعتُ المخلفات في حقيبتي. جبالنا تستحق أن تبقى نظيفة.";
    public const string LitterBonus = "صار الطريق نظيفًا! دفتر جدتي كشف تلميحًا إضافيًا.";
    public const string FigNoMore = "لم يبقَ تين ناضج في هذه الشجرة.";
    public const string FigFalls = "هززتُ الغصن فسقطت تينة ناضجة، وركض البابون خلفها!";
    public const string RocksNeedTool = "الصخور عالقة ببعضها. ربما أستطيع تحريكها بشيء طويل.";
    public const string RocksCleared = "وضعتُ الغصن تحت الصخور فتدحرجت إلى أسفل المنحدر. انفتح الطريق!";
    public const string MixOpen = "أضف المكونات بالترتيب المكتوب في دفتر الجدة.";
    public const string BowlEmptied = "الوعاء فارغ.";
    public const string BowlEmptyLabel = "الوعاء فارغ";
    public const string StepSeparator = "، ثم ";
    public const string MixWrong = "لم يحدث شيء. راجع الترتيب في الدفتر.";
    public const string ColorAlreadyMade = "صنعتُ هذا اللون من قبل.";
    public const string PickColorFirst = "اختر لونًا من اللوحة أولًا.";
    public const string MuralDone = "النقش يلمع بألوانه من جديد.";
    public static readonly string[] MuralMissingColors =
    {
        "بهتت الألوان تمامًا.",
        "أحتاج كل ألوان هذا النقش قبل أن أعيد رسمه."
    };
    public const string GardenWatered = "اندفع الماء إلى البستان. هناك شيء يلمع في الطين!";

    // ---------- Notebook ----------
    public const string NotebookRecipes =
        "الأحمر: مغرة، ثم ماء، ثم صمغ\n" +
        "الأسود: فحم، ثم صمغ، ثم ماء\n" +
        "الأصفر: كركم، ثم ماء، ثم صمغ\n" +
        "الأزرق: نيلي، ثم صمغ، ثم ماء\n" +
        "الأخضر: برسيم، ثم ماء، ثم صمغ";
    public const string HintPrompt = "هل علقت؟ اضغط زر تلميح جديد.";
    public const string NoMoreHints = "لا توجد تلميحات أخرى. تستطيع فعلها!";
    public const string HintLocked = "اجمع 3 قطع من المخلفات من الطريق لتفتح تلميحًا آخر.";

    // ---------- UI labels ----------
    public const string GameTitle = "القَطّ";
    public const string GameSubtitle = "ألوان عسير المفقودة";
    public const string NewGame = "لعبة جديدة";
    public const string Continue = "متابعة";
    public const string About = "عن اللعبة";
    public const string Quit = "خروج";
    public const string Close = "إغلاق";
    public const string Loading = "جارٍ التحميل...";
    public const string Colors = "الألوان";
    public const string Notebook = "الدفتر";
    public const string Hint = "تلميح";
    public const string NextHint = "تلميح جديد";
    public const string NotebookTitle = "دفتر الجدة";
    public const string MixingTitle = "وعاء الخلط";
    public const string Mix = "اخلط";
    public const string EmptyBowl = "أفرغ الوعاء";
    public const string Back = "رجوع";
    public const string Paused = "اللعبة متوقفة";
    public const string Resume = "استئناف";
    public const string MainMenu = "القائمة الرئيسية";
    public const string LevelComplete = "اكتملت المرحلة!";
    public const string ClickToContinue = "اضغط Enter للمتابعة";
    public const string PauseSymbol = "II";

    public const string Settings = "الإعدادات";
    public const string MusicVolume = "الموسيقى";
    public const string EffectsVolume = "المؤثرات";

    // Added after the first review: the player chooses when to leave a finished level.
    public const string NextLevel = "المرحلة التالية";
    public const string KeepExploring = "أكمل الاستكشاف";
    public const string ExitSign = "هذا الطريق يقود إلى المرحلة التالية.";
    public const string ExploreHint = "أستطيع الذهاب إلى المرحلة التالية متى شئت، من اللافتة الذهبية عند نهاية الطريق.";
    public const string ExploreHintMenu = "أستطيع العودة إلى القائمة الرئيسية متى شئت، من الباب الذهبي في آخر المجلس.";
    public const string ExitDoor = "هذا الباب يعيدني إلى القائمة الرئيسية.";
    public const string ExitSignDone = "لم أنتهِ من ترميم النقش بعد. سأعود حين أكمله.";

    public const string AboutText =
        "مغامرة ثنائية الأبعاد بأسلوب أشِر وانقر عن ترميم نقوش القط العسيري في منطقة عسير. " +
        "إنتاج وتطوير: Mohammed Ziyad";
    // The name is Latin and the text ends without a period: RTLTMPro misplaces
    // Arabic commas and periods that touch Latin words (checked with RTLTMPro 4.0.0's fixer).

    public static readonly string[] LoadingTips =
    {
        "اجمع المخلفات من الطريق لتحصل على تلميحات إضافية.",
        "اختر غرضًا من حقيبتك، ثم انقر حيث تريد استخدامه.",
        "القط العسيري مسجل في قائمة اليونسكو للتراث الثقافي غير المادي.",
        "الماء والصمغ يمكن استخدامهما أكثر من مرة."
    };

    // ---------- Level 1: Al-Soudah Forest ----------
    public static class L1
    {
        public const string Title = "غابة السودة";
        public const string IntroCardTitle = "القَطّ: ألوان عسير المفقودة";
        public const string IntroCardChapter = "الفصل الأول: غابة السودة";
        public static readonly string[] Intro =
        {
            "يقول دفتر جدتي إن الرسامات القدامى صنعن كل لون من الجبل نفسه.",
            "الأحمر من التراب، والأسود من النار... سأبدأ من هنا، من غابة السودة.",
            "استخدم الأسهم للمشي والمسافة للقفز. وعندما تظهر فقاعة فوق شيء، اضغط Enter للتفاعل معه."
        };
        public static readonly string[] HamdanIntro =
        {
            "السلام عليكم! أنتِ حفيدة الخالة فاطمة؟",
            "العاصفة مسحت الألوان عن جدران القرية، والكل حزين.",
            "خذي جرة الماء هذه، ستحتاجين الماء لكل لون."
        };
        public static readonly string[] HamdanThanks =
        {
            "انتبهي عند شجرة التين القديمة. يوجد بابون جالس على الطريق ولا يتحرك لأحد.",
            "لكن البابون يحب التين الناضج..."
        };
        public static readonly string[] HamdanRepeat =
        {
            "البابون يحب التين الناضج. وانتبهي للصخور في أعلى الطريق."
        };
        public const string Branch = "غصن عرعر طويل وقوي. قد يفيدني.";
        public const string Gum = "جمعتُ صمغًا لزجًا من شجرة الأكاسيا. تقول جدتي إن الصمغ يثبّت اللون على الجدار.";
        public const string Charcoal = "فحم من نار مخيم قديمة. مناسب للون الأسود.";
        public const string Ochre = "تراب المغرة الأحمر! أول مكون للون الأحمر.";
        public static readonly string[] BaboonLook =
        {
            "البابون جالس في منتصف الطريق ويحدّق بي.",
            "يبدو جائعًا... ربما تُلهيه ثمرة من شجرة التين."
        };
        public static readonly string[] Sign = { "تحذير محفور على الخشب: انهيار صخري، الطريق مغلق." };
        public static readonly string[] Hints =
        {
            "تحدث مع حمدان، عنده شيء تحتاجه لكل الألوان.",
            "شجرة الأكاسيا تعطي الصمغ، ونار المخيم القديمة تعطي الفحم.",
            "البابون يتحرك من أجل الطعام. جرّب شجرة التين.",
            "اختر الغصن من حقيبتك، ثم انقر على الصخور.",
            "الأحمر: مغرة، ماء، صمغ. الأسود: فحم، صمغ، ماء. بعدها لوّن جدار الكوخ."
        };
        public const string Complete = "عاد كوخ الغابة يتوهج بالأحمر والأسود. المحطة التالية: قرية رجال ألمع.";
    }

    // ---------- Level 2: Rijal Almaa Village ----------
    public static class L2
    {
        public const string Title = "قرية رجال ألمع";
        public static readonly string[] Intro =
        {
            "رجال ألمع! الأبراج الحجرية تبدو متعبة بدون ألوانها.",
            "أحتاج الأصفر والأزرق. ربما يساعدني أهل القرية."
        };
        public const string Turmeric = "جرة كركم تُركت لتجف. نادتني الجارة أم علي: خذيها يا بنتي، للجدران!";
        public static readonly string[] FadedWall =
        {
            "رسومات هذا البيت تكاد تختفي.",
            "عندما أنتهي، ستعود القرية كلها ملونة."
        };
        public static readonly string[] SaeedIntro =
        {
            "أهلًا يا رفيف! أحب أن أساعدك، لكني أضعت مفتاح دكاني.",
            "سقط في قناة الماء أثناء العاصفة.",
            "أصلحي بوابات القناة حتى يجري الماء إلى البستان، ربما يخرج المفتاح مع الماء."
        };
        public static readonly string[] SaeedRepeat = { "اللوحة القديمة عند القناة تخبرك أي البوابات تفتحين." };
        public static readonly string[] SaeedThanks =
        {
            "مفتاحي! شكرًا يا رفيف.",
            "خذي أجود ما عندي من النيلي. جدتك كانت تشتري النيلي من أبي."
        };
        public static readonly string[] Sign = { "لوحة قديمة: يشرب البستان من البوابة الأولى والأخيرة. أبقِ الوسطى مغلقة." };
        public const string Alfalfa = "نبت برسيم طازج في البستان المرويّ. جدتي تستخدمه للون الأخضر.";
        public const string Key = "شيء لامع خرج من القناة... إنه مفتاح العم سعيد!";
        public static readonly string[] Hints =
        {
            "أحدهم ترك كركمًا يجف على حافة نافذة.",
            "العم سعيد عنده نيلي، لكنه يريد شيئًا أولًا.",
            "اقرأ اللوحة عند القناة. انقر على البوابة لفتحها أو إغلاقها.",
            "افتح البوابة الأولى والأخيرة، وأغلق الوسطى.",
            "أعطِ المفتاح للعم سعيد: اختره من حقيبتك، ثم انقر عليه."
        };
        public const string Complete = "عادت رجال ألمع تلمع من جديد! جدتي تنتظرني في مجلس الضيوف.";
    }

    // ---------- Level 3: The Guest House Majlis ----------
    public static class L3
    {
        public const string Title = "مجلس الضيوف";
        public static readonly string[] Intro =
        {
            "مجلس جدتي. هنا بدأ كل شيء.",
            "لون واحد أخير، وأكبر جدار على الإطلاق."
        };
        public static readonly string[] GrandmotherIntro =
        {
            "رفيف يا حبيبتي، عدتِ بألوان جبالنا!",
            "لم يبقَ إلا الأخضر: برسيم، ثم ماء، ثم صمغ.",
            "ثم لوّني الجدار الكبير في المجلس، كما كنت أفعل وأنا صغيرة."
        };
        public static readonly string[] GrandmotherRepeat = { "خذي وقتك. لكل شكل لونه." };
        public static readonly string[] Dallah = { "دلة جدتي. رائحتها هيل." };
        public static readonly string[] Hints =
        {
            "تحدث مع الجدة، فهي تعرف وصفة الأخضر.",
            "الأخضر: برسيم، ماء، صمغ.",
            "انظر إلى ألوان الأشكال المتجاورة. النمط يتكرر من الجهتين."
        };
        public const string EndCard = "عادت ألوان عسير.";
        public const string Complete =
            "عادت ألوان عسير. شكرًا لأنك لعبت!\n\n" +
            "لعبة من تطوير: Mohammed Ziyad";
    }
}
