; Greek messages for the designer's setup: the ones its pages, prompts and usual errors show. The rest stay English.
; The file is UTF-8 with a byte-order mark, which is how Inno Setup tells it from an ANSI one.

[LangOptions]
LanguageName=<0395><03BB><03BB><03B7><03BD><03B9><03BA><03AC>
LanguageID=$0408
LanguageCodePage=1253

[Messages]
SetupAppTitle=Εγκατάσταση
SetupWindowTitle=Εγκατάσταση - %1
UninstallAppTitle=Απεγκατάσταση
UninstallAppFullTitle=Απεγκατάσταση - %1
InformationTitle=Πληροφορίες
ConfirmTitle=Επιβεβαίωση
ErrorTitle=Σφάλμα

LastErrorMessage=%1.%n%nΣφάλμα %2: %3
SetupFileMissing=Το αρχείο %1 λείπει από τον φάκελο εγκατάστασης. Διορθώστε το πρόβλημα ή προμηθευτείτε νέο αντίγραφο του προγράμματος.
SetupFileCorrupt=Τα αρχεία εγκατάστασης είναι κατεστραμμένα. Προμηθευτείτε νέο αντίγραφο του προγράμματος.
SetupAlreadyRunning=Η εγκατάσταση εκτελείται ήδη.
WindowsVersionNotSupported=Το πρόγραμμα δεν υποστηρίζει την έκδοση των Windows αυτού του υπολογιστή.
OnlyOnTheseArchitectures=Το πρόγραμμα εγκαθίσταται μόνο σε εκδόσεις των Windows για τις εξής αρχιτεκτονικές επεξεργαστή:%n%n%1
WinVersionTooLowError=Το πρόγραμμα απαιτεί %1 έκδοση %2 ή νεότερη.

PrivilegesRequiredOverrideTitle=Τρόπος εγκατάστασης
PrivilegesRequiredOverrideInstruction=Επιλέξτε τρόπο εγκατάστασης
PrivilegesRequiredOverrideText1=Το %1 μπορεί να εγκατασταθεί για όλους τους χρήστες (απαιτούνται δικαιώματα διαχειριστή) ή μόνο για εσάς.
PrivilegesRequiredOverrideText2=Το %1 μπορεί να εγκατασταθεί μόνο για εσάς ή για όλους τους χρήστες (απαιτούνται δικαιώματα διαχειριστή).
PrivilegesRequiredOverrideAllUsers=Εγκατάσταση για ό&λους τους χρήστες
PrivilegesRequiredOverrideAllUsersRecommended=Εγκατάσταση για ό&λους τους χρήστες (συνιστάται)
PrivilegesRequiredOverrideCurrentUser=Εγκατάσταση μόνο για ε&μένα
PrivilegesRequiredOverrideCurrentUserRecommended=Εγκατάσταση μόνο για ε&μένα (συνιστάται)

ExitSetupTitle=Έξοδος από την εγκατάσταση
ExitSetupMessage=Η εγκατάσταση δεν έχει ολοκληρωθεί. Αν βγείτε τώρα, το πρόγραμμα δεν θα εγκατασταθεί.%n%nΜπορείτε να εκτελέσετε ξανά την εγκατάσταση αργότερα.%n%nΈξοδος;

ButtonBack=< &Πίσω
ButtonNext=&Επόμενο >
ButtonInstall=Ε&γκατάσταση
ButtonCancel=Άκυρο
ButtonYes=&Ναι
ButtonYesToAll=Ναι σε ό&λα
ButtonNo=Ό&χι
ButtonNoToAll=Όχι σε όλ&α
ButtonFinish=&Τέλος
ButtonBrowse=&Αναζήτηση...
ButtonWizardBrowse=Α&ναζήτηση...
ButtonNewFolder=&Νέος φάκελος

SelectLanguageTitle=Γλώσσα εγκατάστασης
SelectLanguageLabel=Επιλέξτε τη γλώσσα που θα χρησιμοποιηθεί κατά την εγκατάσταση.
ClickNext=Πατήστε «Επόμενο» για να συνεχίσετε ή «Άκυρο» για έξοδο.
BrowseDialogTitle=Αναζήτηση φακέλου
BrowseDialogLabel=Επιλέξτε έναν φάκελο από τη λίστα και πατήστε OK.
NewFolderName=Νέος φάκελος

WelcomeLabel1=Εγκατάσταση του [name]
WelcomeLabel2=Θα εγκατασταθεί το [name/ver] στον υπολογιστή σας.%n%nΣυνιστάται να κλείσετε όλες τις άλλες εφαρμογές πριν συνεχίσετε.

WizardSelectDir=Φάκελος προορισμού
SelectDirDesc=Πού θέλετε να εγκατασταθεί το [name];
SelectDirLabel3=Το [name] θα εγκατασταθεί στον παρακάτω φάκελο.
SelectDirBrowseLabel=Πατήστε «Επόμενο» για να συνεχίσετε ή «Αναζήτηση» για να επιλέξετε άλλον φάκελο.
DiskSpaceMBLabel=Απαιτούνται τουλάχιστον [mb] MB ελεύθερου χώρου στον δίσκο.
CannotInstallToNetworkDrive=Δεν είναι δυνατή η εγκατάσταση σε μονάδα δικτύου.
CannotInstallToUNCPath=Δεν είναι δυνατή η εγκατάσταση σε διαδρομή UNC.
InvalidPath=Πρέπει να δώσετε πλήρη διαδρομή με γράμμα μονάδας, για παράδειγμα:%n%nC:\APP%n%nή διαδρομή UNC της μορφής:%n%n\\server\share
InvalidDrive=Η μονάδα ή η διαδρομή UNC που επιλέξατε δεν υπάρχει ή δεν είναι προσβάσιμη. Επιλέξτε άλλη.
DiskSpaceWarningTitle=Ανεπαρκής χώρος στον δίσκο
DiskSpaceWarning=Απαιτούνται τουλάχιστον %1 KB ελεύθερου χώρου, αλλά η επιλεγμένη μονάδα διαθέτει μόνο %2 KB.%n%nΘέλετε να συνεχίσετε;
DirNameTooLong=Το όνομα ή η διαδρομή του φακέλου είναι πολύ μεγάλη.
InvalidDirName=Το όνομα του φακέλου δεν είναι έγκυρο.
BadDirName32=Τα ονόματα φακέλων δεν μπορούν να περιέχουν κανέναν από τους χαρακτήρες:%n%n%1
DirExistsTitle=Ο φάκελος υπάρχει
DirExists=Ο φάκελος:%n%n%1%n%nυπάρχει ήδη. Θέλετε να γίνει η εγκατάσταση σε αυτόν;
DirDoesntExistTitle=Ο φάκελος δεν υπάρχει
DirDoesntExist=Ο φάκελος:%n%n%1%n%nδεν υπάρχει. Θέλετε να δημιουργηθεί;

WizardSelectTasks=Πρόσθετες εργασίες
SelectTasksDesc=Ποιες πρόσθετες εργασίες θέλετε να εκτελεστούν;
SelectTasksLabel2=Επιλέξτε τις πρόσθετες εργασίες που θα εκτελεστούν κατά την εγκατάσταση του [name] και πατήστε «Επόμενο».

WizardReady=Έτοιμο για εγκατάσταση
ReadyLabel1=Όλα είναι έτοιμα για την εγκατάσταση του [name] στον υπολογιστή σας.
ReadyLabel2a=Πατήστε «Εγκατάσταση» για να συνεχίσετε ή «Πίσω» για να δείτε ή να αλλάξετε τις ρυθμίσεις.
ReadyLabel2b=Πατήστε «Εγκατάσταση» για να συνεχίσετε.
ReadyMemoDir=Φάκελος προορισμού:
ReadyMemoTasks=Πρόσθετες εργασίες:

WizardPreparing=Προετοιμασία εγκατάστασης
PreparingDesc=Γίνεται προετοιμασία για την εγκατάσταση του [name] στον υπολογιστή σας.
PreviousInstallNotCompleted=Η εγκατάσταση ή κατάργηση ενός προηγούμενου προγράμματος δεν ολοκληρώθηκε. Πρέπει να γίνει επανεκκίνηση του υπολογιστή.%n%nΜετά την επανεκκίνηση, εκτελέστε ξανά την εγκατάσταση του [name].
CannotContinue=Η εγκατάσταση δεν μπορεί να συνεχιστεί. Πατήστε «Άκυρο» για έξοδο.
ApplicationsFound=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν. Συνιστάται να επιτρέψετε το αυτόματο κλείσιμό τους.
ApplicationsFound2=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν. Συνιστάται να επιτρέψετε το αυτόματο κλείσιμό τους. Μετά την εγκατάσταση θα γίνει προσπάθεια να ανοίξουν ξανά.
CloseApplications=&Αυτόματο κλείσιμο των εφαρμογών
DontCloseApplications=&Να μην κλείσουν οι εφαρμογές
ErrorCloseApplications=Δεν ήταν δυνατό να κλείσουν αυτόματα όλες οι εφαρμογές. Πριν συνεχίσετε, κλείστε όσες χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν.

WizardInstalling=Εγκατάσταση
InstallingLabel=Περιμένετε όσο εγκαθίσταται το [name] στον υπολογιστή σας.
FinishedHeadingLabel=Ολοκλήρωση της εγκατάστασης του [name]
FinishedLabelNoIcons=Η εγκατάσταση του [name] στον υπολογιστή σας ολοκληρώθηκε.
FinishedLabel=Η εγκατάσταση του [name] στον υπολογιστή σας ολοκληρώθηκε. Μπορείτε να ανοίξετε την εφαρμογή από τις συντομεύσεις της.
ClickFinish=Πατήστε «Τέλος» για έξοδο.
FinishedRestartLabel=Για να ολοκληρωθεί η εγκατάσταση του [name], πρέπει να γίνει επανεκκίνηση του υπολογιστή. Να γίνει τώρα;
FinishedRestartMessage=Για να ολοκληρωθεί η εγκατάσταση του [name], πρέπει να γίνει επανεκκίνηση του υπολογιστή.%n%nΝα γίνει τώρα;
YesRadio=&Ναι, επανεκκίνηση τώρα
NoRadio=Ό&χι, θα κάνω επανεκκίνηση αργότερα

SetupAborted=Η εγκατάσταση δεν ολοκληρώθηκε.%n%nΔιορθώστε το πρόβλημα και εκτελέστε την ξανά.
AbortRetryIgnoreSelectAction=Επιλέξτε ενέργεια
AbortRetryIgnoreRetry=&Νέα προσπάθεια
AbortRetryIgnoreIgnore=&Παράβλεψη του σφάλματος και συνέχεια
AbortRetryIgnoreCancel=Ακύρωση της εγκατάστασης

StatusClosingApplications=Κλείσιμο εφαρμογών...
StatusCreateDirs=Δημιουργία φακέλων...
StatusExtractFiles=Αποσυμπίεση αρχείων...
StatusCreateIcons=Δημιουργία συντομεύσεων...
StatusCreateRegistryEntries=Δημιουργία καταχωρήσεων μητρώου...
StatusSavingUninstall=Αποθήκευση στοιχείων απεγκατάστασης...
StatusRunProgram=Ολοκλήρωση εγκατάστασης...
StatusRestartingApplications=Επανεκκίνηση εφαρμογών...
StatusRollback=Αναίρεση αλλαγών...

FileAbortRetryIgnoreSkipNotRecommended=Παράλειψη του α&ρχείου (δεν συνιστάται)
FileAbortRetryIgnoreIgnoreNotRecommended=&Παράβλεψη του σφάλματος και συνέχεια (δεν συνιστάται)
ErrorReplacingExistingFile=Παρουσιάστηκε σφάλμα κατά την αντικατάσταση του υπάρχοντος αρχείου:
ErrorCopying=Παρουσιάστηκε σφάλμα κατά την αντιγραφή αρχείου:

UninstallDisplayNameMarkAllUsers=Όλοι οι χρήστες
UninstallDisplayNameMarkCurrentUser=Τρέχων χρήστης
ConfirmUninstall=Θέλετε σίγουρα να καταργήσετε το %1 και όλα τα στοιχεία του;
OnlyAdminCanUninstall=Η απεγκατάσταση μπορεί να γίνει μόνο από χρήστη με δικαιώματα διαχειριστή.
UninstallStatusLabel=Περιμένετε όσο καταργείται το %1 από τον υπολογιστή σας.
UninstalledAll=Το %1 καταργήθηκε από τον υπολογιστή σας.
UninstalledMost=Η απεγκατάσταση του %1 ολοκληρώθηκε.%n%nΟρισμένα στοιχεία δεν ήταν δυνατό να καταργηθούν. Μπορείτε να τα διαγράψετε εσείς.
UninstalledAndNeedsRestart=Για να ολοκληρωθεί η απεγκατάσταση του %1, πρέπει να γίνει επανεκκίνηση του υπολογιστή.%n%nΝα γίνει τώρα;
WizardUninstalling=Πρόοδος απεγκατάστασης
StatusUninstalling=Απεγκατάσταση του %1...
ShutdownBlockReasonInstallingApp=Γίνεται εγκατάσταση του %1.
ShutdownBlockReasonUninstallingApp=Γίνεται απεγκατάσταση του %1.

[CustomMessages]
NameAndVersion=%1 έκδοση %2
AdditionalIcons=Πρόσθετες συντομεύσεις:
CreateDesktopIcon=Συντόμευση στην &επιφάνεια εργασίας
UninstallProgram=Απεγκατάσταση του %1
LaunchProgram=Άνοιγμα του %1
