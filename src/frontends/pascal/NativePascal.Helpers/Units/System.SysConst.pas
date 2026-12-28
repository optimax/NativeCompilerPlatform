unit System.SysConst;

{ Delphi's System.SysConst, as far as Native Pascal has it (TO-DO-PAS "Compile VCL: System.RTLConsts and System.SysConst"):
  the resource strings the VCL and the run-time library's units it reaches name (System.UIConsts' color value), and
  System.SysUtils raises SDateEncodeError from here, System.Threading SOperationCancelled. Delphi's names and messages
  only, since programs show and compare the messages; a unit's other messages are its own constants. }

interface

resourcestring
  SDateEncodeError = 'Invalid argument to date encode';
  SInvalidColor = '''%s'' is not a valid %s color value';
  SOperationCancelled = 'Operation Cancelled';

implementation

end.
