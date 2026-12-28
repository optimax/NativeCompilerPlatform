unit System.RTLConsts;

{ Delphi's System.RTLConsts, as far as Native Pascal has it (TO-DO-PAS "Compile VCL: System.RTLConsts and System.SysConst"):
  the resource strings the VCL names, with those of the run-time library's units it reaches (System.Actions,
  System.HelpIntfs, System.Win.TaskbarCore and System.Win.Taskbar); the run-time library's units take the ones they raise
  from here (System.SysUtils, System.Classes, System.Contnrs, System.IniFiles, System.IOUtils, System.Masks,
  System.Win.Registry, System.Zip). Delphi's names and messages only,
  since programs show and compare the messages; a unit's other messages are its own constants. }

interface

resourcestring
  { Lists, streams, components and files }
  SArgumentNil = 'Argument must not be nil';
  SAssignError = 'Cannot assign a %s to a %s';
  SBeginInvokeDestroying = 'Cannot call BeginInvoke on a TComponent in the process of destruction';
  SBitsIndexError = 'Bits index out of range';
  SCantWriteResourceStreamError = 'Can''t write to a read-only resource stream';
  SDuplicateItem = 'List does not allow duplicates ($0%x)';
  SDuplicateName = 'A component named %s already exists';
  SIniFileWriteError = 'Unable to write to %s';
  SInvalidImage = 'Invalid stream format';
  SInvalidKnownFilename = 'Invalid filename - %s';
  SInvalidMask = '''%s'' is an invalid mask at (%d)';
  SInvalidName = '''''%s'''' is not a valid component name';
  SInvalidPropertyValue = 'Invalid property value';
  SInvalidRegType = 'Invalid data type for ''%s''';
  SListIndexError = 'List index out of bounds (%d)';
  SListIndexErrorEmptyReason = '.  %s is empty';
  SListIndexErrorRangeReason = '.  %s range is 0..%d';
  SParamIsNil = 'Parameter %s cannot be nil';
  SResNotFound = 'Resource %s not found';

  { Grids, edit masks and printers }
  SFixedColTooBig = 'Fixed column count must be less than column count';
  SFixedRowTooBig = 'Fixed row count must be less than row count';
  SGridTooLarge = 'Grid too large for operation';
  SIndexOutOfRange = 'Grid index out of range';
  SInvalidStringGridOp = 'Cannot insert or delete rows from grid';
  SMaskEditErr = 'Invalid input value.  Use escape key to abandon changes';
  SMaskErr = 'Invalid input value';
  SNotPrinting = 'Printer is not currently printing';
  SPrinting = 'Printing in progress';
  STooManyDeleted = 'Too many rows or columns deleted';

  { Actions }
  SInvalidActionCreation = 'Invalid action creation';
  SInvalidActionEnumeration = 'Invalid action enumeration';
  SInvalidActionRegistration = 'Invalid action registration';
  SInvalidActionUnregistration = 'Invalid action unregistration';

  { Help }
  hNoFilterViewer = 'No help viewer that supports filters';
  SNoContext = 'No context-sensitive help installed';
  SNoContextFound = 'No help found for context %d';
  SNoIndex = 'Unable to open Index';
  SNoSearch = 'Unable to open Search';
  SNoTableOfContents = 'Unable to find a Table of Contents';
  SNothingFound = 'No help found for %s';
  SNoTopics = 'No topic-based help system installed';

  { The taskbar, sharing and WinRT }
  SBitmapPreviewException = 'Failed to set bitmap as preview. Error: %d';
  SButtonsLimitException = 'Windows taskbar only supports %d buttons on preview tabs';
  SCouldNotRegisterTabException = 'Could not register tab. Error %d';
  SInitializeException = 'Could not initialize taskbar. Error: %d';
  SItaskbarInterfaceException = '%s interface is not supported on this OS version';
  SParameterCountExceeded = 'Parameter count exceeded';
  SShareContractNotAvailable = 'ShareContract not available';
  SThumbPreviewException = 'Failed to set bitmap as thumbnail preview. Error: %d';
  SWinRTInstanceError = 'Cannot create instance of class %s';

  { Files, folders and their names }
  SDirectoryAlreadyExists = 'The specified directory already exists';
  SDirectoryInvalid = 'The specified directory name is invalid';
  SDirectoryNotEmpty = 'The specified directory is not empty';
  SDriveNotFound = 'The drive cannot be found';
  SEmptyFileName = 'File name is empty';
  SEmptyPath = 'Path is empty';
  SEmptySearchPattern = 'Search pattern is empty';
  SFileAlreadyExists = 'The specified file already exists';
  SInvalidCharsInFileName = 'Invalid characters in file name';
  SInvalidCharsInPath = 'Invalid characters in path';
  SInvalidCharsInSearchPattern = 'Invalid characters in search pattern';
  SPathFormatNotSupported = 'The path format is not supported';
  SPathNotFound = 'The specified path was not found';
  SSameRootDrive = 'The source and destination paths must contain the same root drive';
  SSourceDirIsDestDir = 'The source directory is the same as the destination directory';
  SSourceFileIsDestFile = 'The source file is the same as the destination file';
  SSpecifiedFileNotFound = 'The specified file was not found';

  { Threads }
  SCheckSynchronizeError = 'CheckSynchronize called from thread $%x, which is NOT the main thread';
  SThreadExternalTerminate = 'Cannot terminate an externally created thread';
  SThreadExternalWait = 'Cannot wait for an externally created thread';
  SThreadStartError = 'Cannot call Start on a running or suspended thread';

implementation

end.
