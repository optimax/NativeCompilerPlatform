program ImportsByIndex;
{ Imports by index (TO-DO-PAS "Native Pascal: COM Interfaces and Imports by Index"): an external routine imported by its
  export's ordinal (external 'oleaut32.dll' index 2), as Delphi imports it, the index a literal or a constant; oleaut32's
  BSTR functions, whose ordinals are fixed, beside the same export imported by its name, and the ordinal's address
  compared with the name's. }
uses
  Winapi.Windows;

const
  OleAut = 'oleaut32.dll';
  FreeIndex = 6;

function AllocByIndex(Text: PWideChar): Pointer; stdcall; external OleAut index 2;
function LengthByIndex(Bstr: Pointer): Cardinal; stdcall; external 'oleaut32' index 7;
procedure FreeByIndex(Bstr: Pointer); stdcall; external OleAut index FreeIndex;
function LengthByName(Bstr: Pointer): Cardinal; stdcall; external OleAut name 'SysStringLen';

var
  Bstr: Pointer;
  Module: HMODULE;
begin
  Bstr := AllocByIndex('native pascal');
  WriteLn('length by index: ', LengthByIndex(Bstr));
  WriteLn('length by name: ', LengthByName(Bstr));
  WriteLn('text: ', PWideChar(Bstr));
  FreeByIndex(Bstr);
  Module := GetModuleHandle(OleAut);
  WriteLn('loaded: ', Module <> 0);
  WriteLn('same export: ', GetProcAddress(Module, PAnsiChar(NativeUInt(7))) = GetProcAddress(Module, 'SysStringLen'));
end.

(* Output:
length by index: 13
length by name: 13
text: native pascal
loaded: TRUE
same export: TRUE
*)
