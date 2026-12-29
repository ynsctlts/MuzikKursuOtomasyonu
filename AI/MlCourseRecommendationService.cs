using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using MuzikKursu.Application;
using MuzikKursu.Domain;
namespace MuzikKursu.AI;

/// <summary>Yerel ML.NET çok sınıflı sınıflandırıcı. Veriler tamamen sentetik eğitim örnekleridir;
/// gerçek öğrenci başarısını veya psikolojik özellikleri ölçtüğü iddia edilmez.</summary>
public sealed class MlCourseRecommendationService : IRecommendationService
{
    public static IReadOnlyList<string> Goals {get;}=Array.AsReadOnly(new[]{"SarkiEsligi","Klasik","Orkestra","Ritim","Vokal","Hobi"});
    public static IReadOnlyList<string> Styles {get;}=Array.AsReadOnly(new[]{"Pop","Rock","Klasik","Caz","Ritim"});
    private readonly MLContext ml=new(seed:42);
    private readonly ITransformer model;
    public double DemoMicroAccuracy {get;}
    public double DemoMacroAccuracy {get;}
    public int TrainingExampleCount {get;}
    public int EvaluationExampleCount {get;}

    public MlCourseRecommendationService()
    {
        // SUNUM NOTU: Modeli 40 kurmaca eğitim örneği ve 10 ayrı kurmaca değerlendirme örneğiyle hazırlıyorum.
        var train=Training(); var test=Evaluation();
        TrainingExampleCount=train.Length; EvaluationExampleCount=test.Length;
        // SUNUM NOTU: Hedef/tarz metinlerini sayısallaştırıp deneyim ve süreyle birleştiriyorum; normalizasyon ve SDCA Maximum Entropy ile sınıflandırma eğitiliyor.
        var pipeline=ml.Transforms.Conversion.MapValueToKey("Label",nameof(Row.Label))
            .Append(ml.Transforms.Categorical.OneHotEncoding("GoalEncoded",nameof(Row.Goal)))
            .Append(ml.Transforms.Categorical.OneHotEncoding("StyleEncoded",nameof(Row.Style)))
            .Append(ml.Transforms.Concatenate("Features","GoalEncoded","StyleEncoded",nameof(Row.ExperienceYears),nameof(Row.HoursPerWeek)))
            .Append(ml.Transforms.NormalizeMeanVariance("Features"))
            .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label","Features"))
            .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));
        // SUNUM NOTU: Fit eğitim verisinden modeli öğrenir. Transform ve Evaluate ayrı sentetik örneklerde başarıyı ölçer; gerçek dünyada garanti vermez.
        model=pipeline.Fit(ml.Data.LoadFromEnumerable(train));
        var scored=model.Transform(ml.Data.LoadFromEnumerable(test));
        var metrics=ml.MulticlassClassification.Evaluate(scored,"Label","Score","PredictedLabel");
        DemoMicroAccuracy=metrics.MicroAccuracy;DemoMacroAccuracy=metrics.MacroAccuracy;
    }
    public Recommendation Recommend(RecommendationInput input)
    {
        if(!Goals.Contains(input.Goal)||!Styles.Contains(input.Style)||
           !float.IsFinite(input.ExperienceYears)||!float.IsFinite(input.HoursPerWeek)||
           input.ExperienceYears<0||input.ExperienceYears>60||input.HoursPerWeek<=0||input.HoursPerWeek>40)
            throw new DomainException("Geçerli hedef, tarz, deneyim ve haftalık süre seçin.");
        // Yeni motor her çağrıda oluşturulur; ortak PredictionEngine eşzamanlı kullanılmaz.
        using var engine=ml.Model.CreatePredictionEngine<Row,Prediction>(model);
        // SUNUM NOTU: Predict öğrenci girdilerine göre enstrüman türü tahmin eder. İnternete veya ChatGPT API'sine ihtiyaç yok.
        var p=engine.Predict(new Row{Goal=input.Goal,Style=input.Style,ExperienceYears=input.ExperienceYears,HoursPerWeek=input.HoursPerWeek});
        if(!Enum.TryParse<Instrument>(p.PredictedLabel,out var instrument))throw new DomainException("Model geçerli öneri üretemedi.");
        return new(instrument,"ML.NET deneme modeli; seçilen hedef, müzik tarzı, deneyim ve haftalık süreye göre önerildi. Eğitim örnekleri sentetiktir; öneri kesin bir değerlendirme değildir.");
    }
    public sealed class Row
    {
        public string Goal {get;set;}="";
        public string Style {get;set;}="";
        public float ExperienceYears {get;set;}
        public float HoursPerWeek {get;set;}
        public string Label {get;set;}="";
    }
    public sealed class Prediction
    {
        [ColumnName("PredictedLabel")] public string PredictedLabel {get;set;}="";
        [ColumnName("Score")] public float[] Score {get;set;}=[];
    }
    private static Row R(string goal,string style,float exp,float hours,Instrument label)=>new(){Goal=goal,Style=style,ExperienceYears=exp,HoursPerWeek=hours,Label=label.ToString()};
    // İnsan tarafından okunabilir, dengeli ve kurmaca etiketli örnekler.
    private static Row[] Training()=>[
        R("SarkiEsligi","Rock",0,2,Instrument.Guitar),R("SarkiEsligi","Pop",1,3,Instrument.Guitar),
        R("Hobi","Rock",0,4,Instrument.Guitar),R("SarkiEsligi","Caz",3,5,Instrument.Guitar),
        R("SarkiEsligi","Rock",2,6,Instrument.Guitar),R("Hobi","Pop",0,2,Instrument.Guitar),
        R("SarkiEsligi","Pop",0,4,Instrument.Guitar),R("Hobi","Rock",4,5,Instrument.Guitar),
        R("Klasik","Klasik",0,3,Instrument.Piano),R("Klasik","Klasik",2,5,Instrument.Piano),
        R("Hobi","Caz",0,3,Instrument.Piano),R("Klasik","Caz",3,5,Instrument.Piano),
        R("Klasik","Pop",1,4,Instrument.Piano),R("Hobi","Klasik",0,2,Instrument.Piano),
        R("Klasik","Klasik",4,7,Instrument.Piano),R("SarkiEsligi","Caz",1,5,Instrument.Piano),
        R("Orkestra","Klasik",0,4,Instrument.Violin),R("Orkestra","Klasik",1,6,Instrument.Violin),
        R("Orkestra","Pop",3,7,Instrument.Violin),R("Orkestra","Klasik",4,8,Instrument.Violin),
        R("Orkestra","Caz",2,5,Instrument.Violin),R("Orkestra","Klasik",2,4,Instrument.Violin),
        R("Orkestra","Pop",0,3,Instrument.Violin),R("Orkestra","Klasik",1,8,Instrument.Violin),
        R("Ritim","Rock",0,3,Instrument.Drums),R("Ritim","Ritim",1,4,Instrument.Drums),
        R("Ritim","Pop",2,5,Instrument.Drums),R("Ritim","Caz",4,7,Instrument.Drums),
        R("Ritim","Rock",3,5,Instrument.Drums),R("Ritim","Ritim",0,2,Instrument.Drums),
        R("Ritim","Pop",0,4,Instrument.Drums),R("Hobi","Ritim",1,3,Instrument.Drums),
        R("Vokal","Pop",0,2,Instrument.Voice),R("Vokal","Rock",2,5,Instrument.Voice),
        R("Vokal","Klasik",1,5,Instrument.Voice),R("Vokal","Caz",3,6,Instrument.Voice),
        R("Vokal","Pop",3,4,Instrument.Voice),R("Vokal","Pop",1,6,Instrument.Voice),
        R("Vokal","Rock",0,3,Instrument.Voice),R("Vokal","Klasik",4,8,Instrument.Voice)
    ];
    // Eğitimde kullanılmayan ayrı sentetik senaryolar; klinik/gerçek dünya doğrulaması değildir.
    private static Row[] Evaluation()=>[
        R("SarkiEsligi","Rock",1,4,Instrument.Guitar),R("SarkiEsligi","Pop",2,3,Instrument.Guitar),
        R("Klasik","Klasik",1,4,Instrument.Piano),R("Klasik","Caz",2,4,Instrument.Piano),
        R("Orkestra","Klasik",1,5,Instrument.Violin),R("Orkestra","Pop",2,6,Instrument.Violin),
        R("Ritim","Ritim",2,4,Instrument.Drums),R("Ritim","Rock",1,5,Instrument.Drums),
        R("Vokal","Pop",2,4,Instrument.Voice),R("Vokal","Caz",1,4,Instrument.Voice)
    ];
}


