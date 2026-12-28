unit SysInit;

{ The unit Delphi's programs and units use after System without naming it: what a module knows of itself, its handle, its
  kind, and a library's notifications (TO-DO-PAS "Native Pascal: The SysInit Unit"). Native Pascal's own code, its names and
  their behaviour from the probes of dcc64 37.0's programs: npas binds it where a program or a unit names one of them (`SysInit.X`,
  or ModuleIsLib, ModuleIsPackage or ModuleIsCpp alone), after System, as if the unit's uses clause named it first. HInstance,
  DllProc and DllProcEx are System's, which declares them for its own code; ModuleIsLib is System's IsLibrary. Left out:
  TlsIndex, the module's index of Windows' thread-local storage, which the platform's code cannot read; TlsLast, a Byte that
  dcc64's own program cannot read (an access violation); ImageBase and __ImageBase, variables that
  dcc64's linker places at the image's first byte; and VclInit, C++Builder's start of the VCL. }

interface

var
  { The image's module handle, the executable's or the library's. }
  HInstance: HINST absolute System.HInstance;
  { Whether the module is a library (a DLL), True in a `library`. }
  ModuleIsLib: Boolean absolute System.IsLibrary;
  { Whether the module is a package, and whether it is C++Builder's: False, Native Pascal making neither. }
  ModuleIsPackage: Boolean;
  ModuleIsCpp: Boolean;
  { What a library calls when a thread starts (2) or ends (3), and when it is unloaded (0); DllProcEx, with a reserved
    pointer, nil, is called instead where it is set. }
  DllProc: TDLLProc absolute System.DllProc;
  DllProcEx: TDLLProcEx absolute System.DllProcEx;

implementation

end.
