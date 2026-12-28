program ComOutUnknownCounts;
{ An out IUnknown parameter and a safecall method's IUnknown result counted as dcc64 37.0 counts them (TO-DO-PAS "Native
  Pascal: An out IUnknown Parameter and a safecall IUnknown Result as dcc64's"): of a program's object (A, given as its
  IInterface) and of a COM reference (B, given as its ICom), through a COM interface's stdcall and safecall methods, counted
  by the class's own printing _AddRef and _Release. The out parameter takes the reference the method gives with its count,
  cleared before the call; a variable assigned the result takes it so too, as dcc64 gives the variable as the method's out
  parameter; a discarded result, and a field's, a record field's and an element's, is held until the routine ends. }

type
  ICom = interface(IUnknown)
    ['{6F1B8C52-3A0D-4E77-9B61-2C4D5E6F7A81}']
    procedure Hello; stdcall;
  end;

  IGiver = interface(IUnknown)
    ['{8A2C9D63-4B1E-4F88-AC72-3D5E6F708B92}']
    procedure Give(out U: IUnknown); stdcall;
    procedure GiveCom(out U: IUnknown); stdcall;
    procedure GiveOut(out U: IUnknown); safecall;
    function GiveS: IUnknown; safecall;
    function GiveComS: IUnknown; safecall;
  end;

  { Counts its IInterface references and its ICom references by its own _AddRef and _Release. }
  TCounted = class(TInterfacedObject, IInterface, ICom)
    Name: string;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Hello; stdcall;
    destructor Destroy; override;
  end;

  TGiver = class(TInterfacedObject, IGiver)
    Held: IInterface;
    HeldCom: ICom;
    procedure Give(out U: IUnknown); stdcall;
    procedure GiveCom(out U: IUnknown); stdcall;
    procedure GiveOut(out U: IUnknown); safecall;
    function GiveS: IUnknown; safecall;
    function GiveComS: IUnknown; safecall;
  end;

function TCounted._AddRef: Integer;
begin
  Result := inherited _AddRef;
  WriteLn('  AddRef ', Name, ' ', Result);
end;

function TCounted._Release: Integer;
begin
  WriteLn('  Release ', Name, ' ', RefCount - 1);
  Result := inherited _Release;
end;

procedure TCounted.Hello;
begin
  WriteLn('  Hello ', Name);
end;

destructor TCounted.Destroy;
begin
  WriteLn('  Destroy ', Name);
  inherited;
end;

procedure TGiver.Give(out U: IUnknown);
begin
  WriteLn(' in Give');
  U := Held;
end;

procedure TGiver.GiveCom(out U: IUnknown);
begin
  WriteLn(' in GiveCom');
  U := HeldCom;
end;

procedure TGiver.GiveOut(out U: IUnknown);
begin
  WriteLn(' in GiveOut');
  U := HeldCom;
end;

function TGiver.GiveS: IUnknown;
begin
  WriteLn(' in GiveS');
  Result := Held;
end;

function TGiver.GiveComS: IUnknown;
begin
  WriteLn(' in GiveComS');
  Result := HeldCom;
end;

var
  G: IGiver;

procedure TestGive;
var
  U: IUnknown;
begin
  WriteLn('Give:');
  G.Give(U);
  WriteLn(' got');
  (U as ICom).Hello;
  WriteLn(' clear');
  U := nil;
  WriteLn(' again');
  G.Give(U);
  G.Give(U);
  WriteLn(' end');
end;

procedure TestGiveCom;
var
  U: IUnknown;
begin
  WriteLn('GiveCom:');
  G.GiveCom(U);
  WriteLn(' got');
  (U as ICom).Hello;
  U := nil;
  WriteLn(' end');
end;

procedure TestGiveOut;
var
  U: IUnknown;
begin
  WriteLn('GiveOut:');
  G.GiveOut(U);
  WriteLn(' got');
  G.GiveOut(U);
  WriteLn(' again');
  U := nil;
  WriteLn(' end');
end;

procedure TestGiveS;
var
  U: IUnknown;
begin
  WriteLn('GiveS:');
  U := G.GiveS;
  WriteLn(' got');
  U := nil;
  WriteLn(' discarded');
  G.GiveS;
  WriteLn(' end');
end;

procedure TestGiveComS;
var
  U: IUnknown;
begin
  WriteLn('GiveComS:');
  U := G.GiveComS;
  WriteLn(' got');
  (U as ICom).Hello;
  U := G.GiveComS;
  WriteLn(' again');
  U := nil;
  WriteLn(' end');
end;

type
  THolder = class
    F: IUnknown;
  end;

  TRec = record
    F: IUnknown;
  end;

{ A field's, a record field's and an element's result held until the routine ends, the place assigned it. }
procedure TestPlaces;
var
  H: THolder;
  R: TRec;
  Arr: array[0..1] of IUnknown;
begin
  H := THolder.Create;
  WriteLn('field:');
  H.F := G.GiveComS;
  WriteLn(' got');
  H.F := G.GiveComS;
  WriteLn(' again');
  H.F := nil;
  WriteLn('record:');
  R.F := G.GiveComS;
  R.F := G.GiveComS;
  WriteLn(' again');
  R.F := nil;
  WriteLn('element:');
  Arr[1] := G.GiveComS;
  Arr[1] := G.GiveComS;
  WriteLn(' again');
  Arr[1] := nil;
  H.Free;
  WriteLn(' end');
end;

var
  Giver: TGiver;
  A, B: TCounted;
begin
  A := TCounted.Create;
  A.Name := 'A';
  B := TCounted.Create;
  B.Name := 'B';
  Giver := TGiver.Create;
  G := Giver;
  WriteLn('hold');
  Giver.Held := A;
  Giver.HeldCom := B;
  TestGive;
  TestGiveCom;
  TestGiveOut;
  TestGiveS;
  TestGiveComS;
  TestPlaces;
  WriteLn('free');
  G := nil;
  WriteLn('done');
end.

(* Output:
hold
  AddRef A 1
  AddRef B 1
Give:
 in Give
  AddRef A 2
 got
  AddRef A 3
  Hello A
 clear
  Release A 2
 again
 in Give
  AddRef A 3
  Release A 2
 in Give
  AddRef A 3
 end
  Release A 2
  Release A 1
GiveCom:
 in GiveCom
  AddRef B 2
 got
  AddRef B 3
  Hello B
  Release B 2
 end
  Release B 1
GiveOut:
 in GiveOut
  AddRef B 2
 got
  Release B 1
 in GiveOut
  AddRef B 2
 again
  Release B 1
 end
GiveS:
 in GiveS
  AddRef A 2
 got
  Release A 1
 discarded
 in GiveS
  AddRef A 2
 end
  Release A 1
GiveComS:
 in GiveComS
  AddRef B 2
 got
  AddRef B 3
  Hello B
  Release B 2
 in GiveComS
  AddRef B 3
 again
  Release B 2
 end
  Release B 1
field:
 in GiveComS
  AddRef B 2
  AddRef B 3
 got
 in GiveComS
  AddRef B 4
  AddRef B 5
  Release B 4
 again
  Release B 3
record:
 in GiveComS
  AddRef B 4
  AddRef B 5
 in GiveComS
  AddRef B 6
  AddRef B 7
  Release B 6
 again
  Release B 5
element:
 in GiveComS
  AddRef B 6
  AddRef B 7
 in GiveComS
  AddRef B 8
  AddRef B 9
  Release B 8
 again
  Release B 7
 end
  Release B 6
  Release B 5
  Release B 4
  Release B 3
  Release B 2
  Release B 1
free
  Release B 0
  Destroy B
  Release A 0
  Destroy A
done
*)
