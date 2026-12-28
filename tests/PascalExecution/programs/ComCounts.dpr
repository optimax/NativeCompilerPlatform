program ComCounts;

{ TO-DO-PAS "Native Pascal: A COM Reference's _Release Returns the Object's Count": _AddRef and _Release called on a COM
  reference give the count the object's own methods give, and count the object, as Delphi calls them through the object's
  table: on a variable and on a function's result, which both hold until the routine ends, as dcc64 does.
  An IUnknown given a COM reference (a Native Pascal IInterface holding the COM object) counts the object as Delphi's
  IUnknown does: each copy one reference, _AddRef and _Release the object's count. A Native Pascal interface's beside.
  The output below is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IComFoo = interface(IUnknown)
    ['{2B7F1C64-0D3E-4A59-8F21-6C4D9B0E7A35}']
    function Value: Integer; stdcall;
  end;

  IPasFoo = interface
    ['{5D1A0B7E-3C2F-4E81-9A64-7B0C2D3E4F51}']
    function Value: Integer;
  end;

  TComFoo = class(TInterfacedObject, IComFoo)
    destructor Destroy; override;
    function Value: Integer; stdcall;
  end;

  TPasFoo = class(TInterfacedObject, IPasFoo)
    function Value: Integer;
  end;

destructor TComFoo.Destroy;
begin
  WriteLn('  TComFoo destroyed');
  inherited;
end;

function TComFoo.Value: Integer;
begin
  Result := 42;
end;

function TPasFoo.Value: Integer;
begin
  Result := 43;
end;

var
  Kept: IComFoo;

function KeptFoo: IComFoo;
begin
  Result := Kept;
end;

procedure Com;
var
  O: TComFoo;
  C: IComFoo;
  U, V: IUnknown;
begin
  O := TComFoo.Create;
  C := O;
  WriteLn('com count ', O.RefCount);
  WriteLn('com addref ', C._AddRef, ' ', O.RefCount);
  WriteLn('com release ', C._Release, ' ', O.RefCount);
  Kept := C;
  WriteLn('kept ', O.RefCount, ' result addref ', KeptFoo._AddRef, ' release ', KeptFoo._Release, ' ', O.RefCount);
  Kept := nil;
  U := C;
  WriteLn('unknown ', O.RefCount, ' addref ', U._AddRef, ' release ', U._Release, ' ', O.RefCount);
  V := U;
  WriteLn('copied ', O.RefCount, ' addref ', V._AddRef, ' release ', V._Release, ' ', O.RefCount);
  V := nil;
  WriteLn('copy gone ', O.RefCount);
  U := nil;
  WriteLn('unknown gone ', O.RefCount, ' value ', C.Value);
  C._AddRef;
  WriteLn('one more ', O.RefCount, ' released ', C._Release, ' ', O.RefCount);
  C := nil;
  WriteLn('end of Com ', O.RefCount);
end;

procedure UnknownLast;
var
  O: TComFoo;
  C: IComFoo;
  U: IUnknown;
begin
  O := TComFoo.Create;
  C := O;
  U := C;
  C := nil;
  WriteLn('unknown alone ', O.RefCount, ' addref ', U._AddRef, ' release ', U._Release);
  U._AddRef;
  WriteLn('unknown released ', U._Release, ' ', O.RefCount);
  U := nil;
  WriteLn('unknown last gone');
end;

procedure Pas;
var
  O: TPasFoo;
  P: IPasFoo;
  I: IInterface;
begin
  O := TPasFoo.Create;
  P := O;
  WriteLn('pas count ', O.RefCount);
  WriteLn('pas addref ', P._AddRef, ' ', O.RefCount);
  WriteLn('pas release ', P._Release, ' ', O.RefCount);
  I := P;
  WriteLn('intf addref ', I._AddRef, ' release ', I._Release, ' ', O.RefCount);
  WriteLn('pas value ', P.Value);
  I := nil;
  P := nil;
end;

begin
  Com;
  UnknownLast;
  Pas;
end.

(* Output:
com count 1
com addref 2 2
com release 1 1
kept 2 result addref 4 release 4 4
unknown 4 addref 5 release 4 4
copied 5 addref 6 release 5 5
copy gone 4
unknown gone 3 value 42
one more 4 released 3 3
end of Com 2
  TComFoo destroyed
unknown alone 1 addref 2 release 1
unknown released 1 1
  TComFoo destroyed
unknown last gone
pas count 1
pas addref 2 2
pas release 1 1
intf addref 3 release 2 2
pas value 43
*)
