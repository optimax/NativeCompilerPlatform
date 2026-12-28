unit BoundExternals;
{ The unit ExternalBindings.dpr uses: routines declared in its interface with their parameters and bound to their libraries
  in its implementation, as Delphi's Windows units bind theirs (TO-DO-PAS "Native Pascal: Routines of a Unit's Interface
  Bound to a Library in Its Implementation"): by the name alone (CharUpper, its import's name given), overloads by their
  whole headings (PtInRect), delayed (QueryPerformanceFrequency), by index (oleaut32's SysAllocString, SysStringLen and
  SysFreeString), the library a constant; UpperOf calls CharUpper before the implementation binds it. Written as a .nlib
  too, whose clients call them as routines of the unit's own. }

interface

type
  TRect = record
    Left, Top, Right, Bottom: Integer;
  end;
  PRect = ^TRect;

  TPoint = record
    X, Y: Integer;
  end;

function CharUpper(Text: PChar): PChar; stdcall;
function PtInRect(const Rect: TRect; Point: TPoint): LongBool; overload; stdcall;
function PtInRect(Rect: PRect; Point: TPoint): LongBool; overload; stdcall;
function QueryPerformanceFrequency(var Frequency: Int64): LongBool; stdcall;
function SysAllocString(Text: PChar): Pointer; stdcall;
function SysStringLen(Text: Pointer): Cardinal; stdcall;
procedure SysFreeString(Text: Pointer); stdcall;
function UpperOf(const S: string): string;

implementation

const
  user32 = 'user32.dll';
  kernel32 = 'kernel32.dll';
  oleaut32 = 'oleaut32.dll';

function UpperOf(const S: string): string;
begin
  Result := S;
  UniqueString(Result);
  CharUpper(PChar(Result));
end;

function CharUpper; external user32 name 'CharUpperW';
function PtInRect(const Rect: TRect; Point: TPoint): LongBool; external user32 name 'PtInRect';
function PtInRect(Rect: PRect; Point: TPoint): LongBool; external user32 name 'PtInRect';
function QueryPerformanceFrequency; external kernel32 name 'QueryPerformanceFrequency' delayed;
function SysAllocString; external oleaut32 index 2;
function SysStringLen; external oleaut32 index 7;
procedure SysFreeString; external oleaut32 index 6;

end.
