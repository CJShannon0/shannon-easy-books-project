using System.Reflection;
using System.Xml.Linq;
using UnityEngine.UIElements;

namespace Scripts.UnitTests;

public class UIManager_Tests
{
    #region Set Visual Elements Test
    [Fact]
    public void SetVisualElements_AssignsEveryField()
    {
        var projectRoot = FindProjectRoot();
        var indexPath = Path.Combine(projectRoot, "Assets", "UserInterface", "UXML", "index.uxml");
        var root = LoadIndexUxml(indexPath, projectRoot);
        var uiManager = new UIManager
        {
            Component = new UIDocument(root)
        };
        var setVisualElements = typeof(UIManager).GetMethod(
            "SetVisualElements",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(setVisualElements);
        setVisualElements.Invoke(uiManager, null);

        var fields = typeof(UIManager).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsType<Button>(
            fields.Single(field => field.Name == "_editTransButton").GetValue(uiManager));

        var addTransactionButtons = Assert.IsType<List<Button>>(
            fields.Single(field => field.Name == "_addTransButtons").GetValue(uiManager));
        Assert.Equal(2, addTransactionButtons.Count);

        var unassignedFields = fields
            .Where(field => field.GetValue(uiManager) is null)
            .Select(field => field.Name);

        Assert.Empty(unassignedFields);
    }

    private static string FindProjectRoot()
    {
        for (DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory != null;
             directory = directory.Parent)
        {
            var indexPath = Path.Combine(directory.FullName, "Assets", "UserInterface", "UXML", "index.uxml");
            if (File.Exists(indexPath))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate index.uxml in the Unity project.");
    }

    private static VisualElement LoadIndexUxml(string indexPath, string projectRoot)
    {
        var root = new VisualElement();
        AddDocumentContents(indexPath, projectRoot, root);
        return root;
    }

    private static void AddDocumentContents(string uxmlPath, string projectRoot, VisualElement parent)
    {
        var document = XDocument.Load(uxmlPath);
        if (document.Root == null)
        {
            throw new InvalidDataException($"UXML document has no root element: {uxmlPath}");
        }

        var templates = document.Descendants()
            .Where(element => element.Name.LocalName == "Template")
            .Where(element => element.Attribute("name") != null && element.Attribute("src") != null)
            .ToDictionary(
                element => (string)element.Attribute("name")!,
                element => ResolveTemplatePath((string)element.Attribute("src")!, projectRoot));

        foreach (var element in document.Root.Elements())
        {
            AddUxmlElement(element, projectRoot, templates, parent);
        }
    }

    private static void AddUxmlElement(
        XElement element,
        string projectRoot,
        Dictionary<string, string> templates,
        VisualElement parent)
    {
        switch (element.Name.LocalName)
        {
            case "Template":
            case "Style":
            case "Bindings":
            case "DataBinding":
                return;
            case "Instance":
                var templateName = (string?)element.Attribute("template");
                if (templateName == null || !templates.TryGetValue(templateName, out var templatePath))
                {
                    throw new InvalidDataException($"UXML instance references an unknown template: {templateName}");
                }

                AddDocumentContents(templatePath, projectRoot, parent);
                return;
        }

        var visualElement = CreateVisualElement(element);
        parent.Add(visualElement);

        foreach (var child in element.Elements())
        {
            AddUxmlElement(child, projectRoot, templates, visualElement);
        }
    }

    private static VisualElement CreateVisualElement(XElement element)
    {
        var name = (string?)element.Attribute("name") ?? string.Empty;
        return element.Name.LocalName switch
        {
            "Label" => new Label(name),
            "ListView" => new ListView(name),
            "Button" => new Button(name),
            "IntegerField" => new IntegerField(name),
            "TextField" => new TextField(name),
            "Tab" => new Tab(name),
            "DropdownField" => new DropdownField(name),
            _ => new VisualElement(name)
        };
    }

    private static string ResolveTemplatePath(string source, string projectRoot)
    {
        const string projectPrefix = "project://database/";
        if (!source.StartsWith(projectPrefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Unsupported UXML template path: {source}");
        }

        var relativePath = source.Substring(projectPrefix.Length).Split('?', '#')[0];
        return Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
    #endregion
    #region Filter Message Tests

    [Fact]
    public void FilterMessageByName_ReturnsMatchingLabelAndNullForUnknownName()
    {
        var uiManager = new UIManager();
        var firstMessage = new Label("HomeAmountNegativeError");
        var secondMessage = new Label("HomeCategoryNullError");
        var messagesField = typeof(UIManager).GetField(
            "_messages",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(messagesField);
        messagesField.SetValue(uiManager, new List<Label> { firstMessage, secondMessage });

        var filterMessageByName = typeof(UIManager).GetMethod(
            "FilterMessageByName",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(filterMessageByName);
        var result = Assert.IsType<Label>(filterMessageByName.Invoke(
            uiManager,
            new object[] { "HomeCategoryNullError" }));
        Assert.Same(secondMessage, result);

        Assert.Null(filterMessageByName.Invoke(
            uiManager,
            new object[] { "UnknownError" }));
    }

    #endregion
    #region Transaction IO Tests

    [Fact]
    public void SortByDate_ReturnsRecordsInChronologicalOrder()
    {
        var records = new List<string[]>
        {
            new[] { "1", "04/15/2024" },
            new[] { "2", "01/02/2024" },
            new[] { "3", "01/02/2024" }
        };
        var sortByDate = typeof(TransactionIO).GetMethod(
            "SortByDate",
            BindingFlags.Static | BindingFlags.NonPublic);

        Assert.NotNull(sortByDate);
        var sortedRecords = Assert.IsType<List<string[]>>(
            sortByDate.Invoke(null, new object[] { records }));

        Assert.Equal(new[] { "2", "3", "1" }, sortedRecords.Select(record => record[0]));
    }

    [Theory]
    [InlineData("1/2/2024")]
    [InlineData("01/2/2024")]
    [InlineData("1/02/2024")]
    [InlineData("01/02/2024")]
    [InlineData("01022024")]
    public void TestVarFormats_ReturnsNoErrorsForSupportedDateFormats(string date)
    {
        var variables = CreateTransactionVariables(date: date);

        Assert.Empty(CallTestVarFormats(variables));
    }

    [Theory]
    [InlineData(-1, 0, "vendor", "01/02/2024", 1)]
    [InlineData(1, -1, "vendor", "01/02/2024", 2)]
    [InlineData(1, 0, null, "01/02/2024", 3)]
    [InlineData(1, 0, "vendor", null, 4)]
    [InlineData(1, 0, "vendor", "2024-01-02", 5)]
    public void TestVarFormats_ReturnsSpecificErrorCode(
        float amount,
        int category,
        string? vendor,
        string? date,
        int expectedError)
    {
        var variables = CreateTransactionVariables(amount, category, vendor, date);

        var errors = CallTestVarFormats(variables);

        Assert.Single(errors);
        Assert.Equal(expectedError, errors[0]);
    }

    private static UIVariables CreateTransactionVariables(
        float amount = 1,
        int category = 0,
        string? vendor = "vendor",
        string? date = "01/02/2024")
    {
        return new UIVariables
        {
            amount = amount,
            category = category,
            vendor = vendor!,
            date = date!
        };
    }

    private static List<int> CallTestVarFormats(UIVariables variables)
    {
        var variablesField = typeof(TransactionIO).GetField(
            "vars",
            BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(variablesField);
        variablesField.SetValue(null, variables);

        return TransactionIO.TestVarFormats();
    }
    #endregion
    #region SummaryCalculator Tests

    [Fact]
    public void CalculateTotal_SumsCategoriesForSelectedYearOnly()
    {
        SummaryCalculator.vars = new UIVariables { yearSelected = 2024 };
        var document = new List<string>
        {
            "1,01/02/2024,Acme,0,10,first",
            "2,04/15/2024,Acme,0,5,second",
            "3,12/31/2024,Acme,1,7,third",
            "4,01/01/2023,Acme,0,100,previous year",
            "5,01/01/2025,Acme,1,200,next year"
        };

        var actual = SummaryCalculator.CalculateTotal(document);
        var expected = new float[Categories.categories.Length];
        expected[0] = 15;
        expected[1] = 7;

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void CalculateTotal_ReturnsZeroForEveryCategoryWhenDocumentIsEmpty()
    {
        SummaryCalculator.vars = new UIVariables { yearSelected = 2024 };

        var actual = SummaryCalculator.CalculateTotal(new List<string>());

        Assert.Equal(Categories.categories.Length, actual.Length);
        Assert.All(actual, amount => Assert.Equal(0f, amount));
    }

    #endregion
}
