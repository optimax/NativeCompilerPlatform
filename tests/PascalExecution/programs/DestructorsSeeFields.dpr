program DestructorsSeeFields;
{ A chain of three classes, each with a string, an interface and a managed record of its own, the two derived ones a
  dynamic array too, each destructor calling inherited and reading, through a virtual method, every field of the
  object, the derived classes' too: every destructor runs first, each finding every field alive, and then the fields
  are released, the most derived class's first, each class's from the last, a managed record's Finalize first, as
  dcc64 37.0 frees an object, by Free, Destroy and FreeAndNil (TO-DO-PAS "Native Pascal: A Class Derived From C#
  Releases Its Fields After the Last Destructor, as dcc64", which made the platform's order this for every language).
  Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TMan = record
    N: string;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  TA = class
    AName: string;
    AIntf: IInterface;
    ARec: TMan;
    constructor Create(K: Integer);
    destructor Destroy; override;
    function Describe: string; virtual;
  end;

  TB = class(TA)
    BName: string;
    BIntf: IInterface;
    BRec: TMan;
    BArr: TArray<string>;
    constructor Create(K: Integer);
    destructor Destroy; override;
    function Describe: string; override;
  end;

  TC = class(TB)
    CName: string;
    CIntf: IInterface;
    CRec: TMan;
    CArr: TArray<string>;
    constructor Create(K: Integer);
    destructor Destroy; override;
    function Describe: string; override;
  end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNoisy.Destroy;
begin
  Writeln('  release ', FName);
  inherited;
end;

class operator TMan.Initialize(out R: TMan);
begin
  R.N := '';
end;

class operator TMan.Finalize(var R: TMan);
begin
  if R.N <> '' then Writeln('  finalize ', R.N);
end;

constructor TA.Create(K: Integer);
begin
  inherited Create;
  AName := 'a' + IntToStr(K);
  AIntf := TNoisy.Create('AIntf');
  ARec.N := 'ARec' + IntToStr(K);
end;

destructor TA.Destroy;
begin
  Writeln('  TA.Destroy sees ', Describe);
  inherited;
end;

function TA.Describe: string;
begin
  Result := AName + ' ' + ARec.N;
end;

constructor TB.Create(K: Integer);
begin
  inherited Create(K);
  BName := 'b' + IntToStr(K);
  BIntf := TNoisy.Create('BIntf');
  BRec.N := 'BRec' + IntToStr(K);
  SetLength(BArr, 2);
  BArr[0] := 'b0' + IntToStr(K);
end;

destructor TB.Destroy;
begin
  Writeln('  TB.Destroy sees ', Describe);
  inherited;
end;

function TB.Describe: string;
begin
  Result := inherited Describe + ' ' + BName + ' ' + BRec.N + ' ' + IntToStr(Length(BArr)) + ' ' + BArr[0]
    + ' ' + BoolToStr(BIntf <> nil, True);
end;

constructor TC.Create(K: Integer);
begin
  inherited Create(K);
  CName := 'c' + IntToStr(K);
  CIntf := TNoisy.Create('CIntf');
  CRec.N := 'CRec' + IntToStr(K);
  SetLength(CArr, 3);
  CArr[0] := 'c0' + IntToStr(K);
end;

destructor TC.Destroy;
begin
  Writeln('  TC.Destroy sees ', Describe);
  inherited;
end;

function TC.Describe: string;
begin
  Result := inherited Describe + ' ' + CName + ' ' + CRec.N + ' ' + IntToStr(Length(CArr)) + ' ' + CArr[0]
    + ' ' + BoolToStr(CIntf <> nil, True);
end;

var
  A: TA;
  C: TC;

begin
  Writeln('Free');
  A := TC.Create(1);
  A.Free;
  Writeln('Destroy');
  C := TC.Create(2);
  C.Destroy;
  Writeln('FreeAndNil');
  A := TB.Create(3);
  FreeAndNil(A);
  Writeln('done');
end.

(* Output:
Free
  TC.Destroy sees a1 ARec1 b1 BRec1 2 b01 True c1 CRec1 3 c01 True
  TB.Destroy sees a1 ARec1 b1 BRec1 2 b01 True c1 CRec1 3 c01 True
  TA.Destroy sees a1 ARec1 b1 BRec1 2 b01 True c1 CRec1 3 c01 True
  finalize CRec1
  release CIntf
  finalize BRec1
  release BIntf
  finalize ARec1
  release AIntf
Destroy
  TC.Destroy sees a2 ARec2 b2 BRec2 2 b02 True c2 CRec2 3 c02 True
  TB.Destroy sees a2 ARec2 b2 BRec2 2 b02 True c2 CRec2 3 c02 True
  TA.Destroy sees a2 ARec2 b2 BRec2 2 b02 True c2 CRec2 3 c02 True
  finalize CRec2
  release CIntf
  finalize BRec2
  release BIntf
  finalize ARec2
  release AIntf
FreeAndNil
  TB.Destroy sees a3 ARec3 b3 BRec3 2 b03 True
  TA.Destroy sees a3 ARec3 b3 BRec3 2 b03 True
  finalize BRec3
  release BIntf
  finalize ARec3
  release AIntf
done
*)
