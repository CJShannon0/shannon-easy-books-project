using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIManager : MonoBehaviour
{
    public UIVariables vars;
    public VisualTreeAsset transRecord;
    public VisualTreeAsset summEntry;
    //global variables
    private VisualElement _root;
    private Label _busSelectedText;

    private ListView _transactionList;
    private Tab _transListTab;

    private VisualElement _transPopup;
    private Button _openAddTransPopupButton;
    private Button _closeAddTransPopupButton;

    private VisualElement _editPopup;
    private Button _editTransButton;
    private Button _closeEditTransPopupButton;

    private VisualElement _deletePopup;
    private Button _confirmDeleteButton;
    private Button _closeDeletePopupButton;

    private Tab _summaryTab;
    private ListView _summaryList;
    private Button _exportButton;

    private VisualElement _exportWebPopup;
    private Button _closeWebPopupButton;

    private DropdownField _helpDropdown;
    private List<VisualElement> _helpPanels;

    private DropdownField _businessDropdown;
    private TextField _addBusinessField;
    private Button _addBusinessButton;
    private List<Button> _addTransButtons;

    private VisualElement _deleteBusinessPopup;
    private Button _openDeleteBusinessPopupButton;
    private Button _confirmDeleteBusinessButton;
    private Button _closeDeleteBusinessessPopupButon;

    private List<Label> _messages;

    private List<Button> _year_L;
    private List<Button> _year_R;
    private List<IntegerField> _yearField;

    //Runs on startup
    public void Start()
    {
        TransactionIO.Initialize(vars,transRecord);
        SummaryCalculator.Initialize(vars,summEntry);
        ResetScriptableObject();
        SetVisualElements();
        RegisterUICallbacks();
        UpdateBusinessList();
    }

    private void SetVisualElements()
    {
        _root = GetComponent<UIDocument>().rootVisualElement;
        _busSelectedText = _root.Q<Label>("BusinessText");
        
        _transListTab = _root.Q<Tab>("TransactionsScreen");
        _transactionList = _root.Q<ListView>("TransactionList");
        _transactionList.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
        
        _transPopup = _root.Q<VisualElement>("TransactionPopup");
        _openAddTransPopupButton = _root.Q<Button>("OpenAddTransactionPopupButton");
        _closeAddTransPopupButton = _root.Q<Button>("CloseAddTransactionPopupButton");
        
        _editPopup = _root.Q<VisualElement>("EditTransactionPopup");
        _editTransButton = _root.Q<Button>("EditTransactionButton");
        _closeEditTransPopupButton = _root.Q<Button>("CloseEditTransactionPopupButton");

        _deletePopup = _root.Q<VisualElement>("DeleteTransactionPopup");
        _confirmDeleteButton = _root.Q<Button>("ConfirmDeleteButton");
        _closeDeletePopupButton = _root.Q<Button>("CancelDeleteButton");

        _summaryTab = _root.Q<Tab>("SummaryScreen");
        _summaryList = _root.Q<ListView>("SummaryListView");
        _exportButton = _root.Q<Button>("ExportButton");

        _exportWebPopup = _root.Q<VisualElement>("ExportWebPopup");
        _closeWebPopupButton = _root.Q<Button>("CloseExportPopupButton");

        _helpDropdown = _root.Q<DropdownField>("HelpDropdown");
        _helpPanels = _root.Query<VisualElement>("HelpPanel").ToList();

        _addBusinessField = _root.Q<TextField>("AddBusinessField");
        _addBusinessButton = _root.Q<Button>("AddBusinessButton");
        _businessDropdown = _root.Q<DropdownField>("BusinessDropdown");

        _deleteBusinessPopup = _root.Q<VisualElement>("DeleteBusinessPopup");
        _openDeleteBusinessPopupButton = _root.Q<Button>("DeleteBusinessButton");
        _confirmDeleteBusinessButton = _root.Q<Button>("ConfirmDeleteBusinessButton");
        _closeDeleteBusinessessPopupButon = _root.Q<Button>("CancelDeleteBusinessButton");

        _addTransButtons = _root.Query<Button>("AddTransactionButton").ToList();

        _messages = _root.Query<Label>(null, className:"message").ToList();

        _year_L = _root.Query<Button>("YearButton_L").ToList();
        _year_R = _root.Query<Button>("YearButton_R").ToList();
        _yearField = _root.Query<IntegerField>("YearField").ToList();

        SetFloatFieldTextFormat(_root.Query<FloatField>().ToList());

        //Edit transaction buttons need to be set after the list is constructed
    }

    private void RegisterUICallbacks()
    {
        _transListTab.selected += (Tab tab) => UpdateTransList();
        _openAddTransPopupButton.clicked += () => OpenPopup(_transPopup);
        _closeAddTransPopupButton.clicked += () => ClosePopup(_transPopup);

        _editTransButton.clicked += () => EditTransaction();
        _closeEditTransPopupButton.clicked += () => ClosePopup(_editPopup);
        _closeEditTransPopupButton.clicked += () => ResetScriptableObject();

        _confirmDeleteButton.clicked += () => DeleteTransaction();
        _closeDeletePopupButton.clicked += () => ClosePopup(_deletePopup);

        _summaryTab.selected += (Tab tab) => UpdateSummary();
        _exportButton.clicked += () => ExportSummary();
        _closeWebPopupButton.clicked += () => ClosePopup(_exportWebPopup);

        _helpDropdown.RegisterValueChangedCallback(evt => FilterHelpScreen(_helpDropdown.index));

        _businessDropdown.RegisterValueChangedCallback(evt => UpdateBusiness());
        _addBusinessButton.clicked += () => AddBusiness();

        _openDeleteBusinessPopupButton.clicked += () => OpenPopup(_deleteBusinessPopup);
        _confirmDeleteBusinessButton.clicked += () => DeleteBusiness();
        _closeDeleteBusinessessPopupButon.clicked += () => ClosePopup(_deleteBusinessPopup);

        foreach(Button b in _addTransButtons) b.clicked += () => AddTransaction();

        foreach(Button b in _year_L) b.clicked += () => ChangeYear(-1);        
        foreach(Button b in _year_R) b.clicked += () => ChangeYear(1);
        foreach(IntegerField f in _yearField) f.RegisterValueChangedCallback(evt => SetYear());

        //Edit and delete transaction buttons need to be registered need to be set after the list is contructed
    }

    private void ResetScriptableObject()
    {
        vars.vendor = null;
        vars.date = null;
        vars.amount = 0;
        vars.category = 0;
        vars.notes = null;
    }
    private void ChangeYear(int amount)
    {
        vars.yearSelected += amount;
    }

    private void SetYear()
    {
        Debug.Log("change year event triggered");
        UpdateSummary();
        UpdateTransList();
    }

    private void UpdateTransList()
    {
        Debug.Log("update transaction list event triggered");
        TransactionIO.UpdateTransactionList(_transactionList, SetTransactionRecordEvents);
    }
    private void OpenPopup(VisualElement panel)
    {
        Debug.Log("open popup event triggered");
        panel.RemoveFromClassList("hidden");
    }

    private void ClosePopup(VisualElement panel)
    {
        Debug.Log("close popup event triggered");
        panel.AddToClassList("hidden");
    }
    private void UpdateSummary()
    {
        Debug.Log("update summary event triggered");
        SummaryCalculator.UpdateSummaryList(_summaryList);
    }

    private void ExportSummary()
    {
        Debug.Log("export summary event triggered");

        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            OpenPopup(_exportWebPopup);
        }
        else
        {
            SummaryCalculator.ExportSummary();   
        }
    }

    //Used to populate dropdown menu
    private void UpdateBusinessList()
    {
        Debug.Log("update business list event triggered");
        _businessDropdown.choices = new List<string>();
        _businessDropdown.choices = vars.businessesList;
        _businessDropdown.index = vars.businessIndex;
    }

    private void UpdateBusiness()
    {
        Debug.Log("update business event triggered");
        vars.businessIndex = _businessDropdown.index;

        if(vars.businessIndex == -1)
        {
            vars.businessSelected = "";
        }
        else
        {
            vars.businessSelected = vars.businessesList[vars.businessIndex];
        }

        TransactionIO.UpdateIOPaths();
    }

    private void AddBusiness()
    {
        Debug.Log("add business event triggered");
        HideMessages();

        string newBusiness = _addBusinessField.value;
        if(newBusiness != null && !vars.businessesList.Contains(newBusiness))
        {
            vars.businessesList.Add(newBusiness);
            _addBusinessField.value = null;
            vars.businessIndex = vars.businessesList.Count - 1;
            UpdateBusinessList();
        }
        else if(newBusiness == null) return;
        else
        {
            Label error = FilterMessageByName("BusinessSameNameError");
            error.RemoveFromClassList("hidden");
        }
    }

    private void DeleteBusiness()
    {
        string deletedBusiness = vars.businessSelected;
        TransactionIO.DeleteBusinessFile();
        vars.businessesList.Remove(deletedBusiness);
        _businessDropdown.choices.Remove(deletedBusiness);
        _businessDropdown.index = -1;
        ClosePopup(_deleteBusinessPopup);
    }

    private void AddTransaction()
    {
        Debug.Log("add transaction event triggered");
        HideMessages();
        List<int> success = TransactionIO.InputTransaction();

        if(success.Count == 0) 
        {
            ResetScriptableObject();
            UpdateTransList();
        }
        else
        {
            Label error;
            //create error message
            //Amount < 0
            if(success.Contains(1))
            {
                error = FilterMessageByName("HomeAmountNegativeError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransAmountNegativeError");
                error.RemoveFromClassList("hidden");
            }
            //Category Empty
            if(success.Contains(2))
            {
                error = FilterMessageByName("HomeCategoryNullError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransCategoryNullError");
                error.RemoveFromClassList("hidden");
            }
            //Vendor null
            if(success.Contains(3))
            {
                error = FilterMessageByName("HomeVendorNullError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransVendorNullError");
                error.RemoveFromClassList("hidden");
            }
            //Date null
            if(success.Contains(4))
            {
                error = FilterMessageByName("HomeDateNullError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransDateNullError");
                error.RemoveFromClassList("hidden");
            }
            //Date format
            if(success.Contains(5))
            {
                error = FilterMessageByName("HomeDateFormatError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransDateFormatError");
                error.RemoveFromClassList("hidden");
            }
            if(success.Contains(6))
            {
                error = FilterMessageByName("HomeNoBusinessSelectedError");
                error.RemoveFromClassList("hidden");
                error = FilterMessageByName("TransNoBusinessSelectedError");
                error.RemoveFromClassList("hidden");
            }
        }
    }

    private void EditTransaction()
    {
        Debug.Log("edit transaction event triggered");
        List<int> success = TransactionIO.EditTransaction(vars.idSelected);

        if(success.Count == 0) 
        {
            ClosePopup(_editPopup);
            ResetScriptableObject();
            UpdateTransList();
        }
        else
        {
            Label error;
            //create error message
            //Amount < 0
            if(success.Contains(1))
            {
                error = FilterMessageByName("EditAmountNegativeError");
                error.RemoveFromClassList("hidden");
            }
            //Category Empty
            if(success.Contains(2))
            {
                error = FilterMessageByName("EditCategoryNullError");
                error.RemoveFromClassList("hidden");
            }
            //Vendor null
            if(success.Contains(3))
            {
                error = FilterMessageByName("EditVendorNullError");
                error.RemoveFromClassList("hidden");
            }
            //Date null
            if(success.Contains(4))
            {
                error = FilterMessageByName("EditDateNullError");
                error.RemoveFromClassList("hidden");
            }
            //Date format
            if(success.Contains(5))
            {
                error = FilterMessageByName("EditDateFormatError");
                error.RemoveFromClassList("hidden");
            }
            if(success.Contains(6))
            {
                error = FilterMessageByName("EditNoBusinessSelectedError");
                error.RemoveFromClassList("hidden");
            }
        }
    }

    private void DeleteTransaction()
    {
        Debug.Log("delete transaction event triggered");
        TransactionIO.DeleteTransaction(vars.idSelected);
        ClosePopup(_deletePopup);
        UpdateTransList();
    }

    private void SetTransactionRecordEvents(VisualElement trans)
    {
        IntegerField idField = trans.Q<IntegerField>("TransactionID");
        Button deleteButton = trans.Q<Button>("DeleteButton");
        Button editButton = trans.Q<Button>("EditButton");

        deleteButton.clicked += () =>
        {
            vars.idSelected = idField.value;
            OpenPopup(_deletePopup);
        };
        editButton.clicked += () =>
        {
            TransactionIO.SetTempVariablesForEditing(idField.value);
            OpenPopup(_editPopup);
        };
    }

    private void FilterHelpScreen(int index)
    {
        Debug.Log("filter help screen event triggered.");
        foreach(VisualElement panel in _helpPanels)
        {
            panel.RemoveFromClassList("hidden");
        }

        if(index == 0) return;
        index--;

        for(int j = 0; j < _helpPanels.Count; j++)
        {
            if(index != j)
            {
                _helpPanels[j].AddToClassList("hidden");
            }
        }
    }

    private void HideMessages()
    {
        foreach(Label m in _messages)
        {
            m.AddToClassList("hidden");
        }
    }

    private Label FilterMessageByName(string name)
    {

        foreach(Label l in _messages)
        {
            if(l.name == name)
            {
                return l;
            }
        }

        return null;
    }

    private void SetFloatFieldTextFormat(List<FloatField> fields)
    {
        foreach(FloatField f in fields)
        {
            f.formatString = "#,##0.00";
        }
    }
}
