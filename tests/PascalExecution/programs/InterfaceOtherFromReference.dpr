program InterfaceOtherFromReference;

{ A method reference that no name reads (a pointer's target, a function's result, called or not) cast to an interface other
  than IInterface, IFoo(PR^), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Interface Other Than IInterface From a
  Reference-to Value"): the reference's own interface whatever it is, so that the first method after IInterface's, an
  ancestor interface's first, calls the reference with its arguments and gives its result; two casts of one reference are
  one interface, which is the reference's IInterface too; Supports finds no IFoo in it; nil of a nil reference. It keeps
  the reference until the last interface lets go of it, which an object the reference captures shows when it is freed;
  a function's result is held until the routine ends, as Delphi holds it. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure(N: Integer);
  PRP = ^TRP;
  TRS = reference to function(const S: string; N: Integer): string;
  PRS = ^TRS;

  IFoo = interface
    ['{5A1C2E3D-4B5F-4A6B-8C7D-9E0F1A2B3C4D}']
    function Get: Integer;
  end;

  IFoo2 = interface(IFoo)
    function Get2: Integer;
  end;

  IShow = interface
    procedure Show(N: Integer);
  end;

  IText = interface
    function Text(const S: string; N: Integer): string;
  end;

  TNote = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

constructor TNote.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNote.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function Noted(const Name: string; N: Integer): TRI;
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  Result := function: Integer begin if Note <> nil then Result := N else Result := -1; end;
end;

function NotedShow(const Name: string): TRP;
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  Result := procedure(N: Integer) begin if Note <> nil then WriteLn('Show ', N); end;
end;

function GetRI: TRI;
begin
  Result := Noted('g', 5);
end;

procedure TakeFoo(const F: IFoo);
begin
  WriteLn('TakeFoo ', F.Get);
end;

procedure Casts;
var
  R: TRI;
  PR: PRI;
  P: TRP;
  PP: PRP;
  S: TRS;
  PS: PRS;
  I: IInterface;
  F, F2: IFoo;
  G: IFoo2;
  Sh: IShow;
  T: IText;
begin
  R := Noted('a', 3);
  PR := @R;
  F := IFoo(PR^);
  WriteLn('Get ', F.Get);
  F2 := IFoo(PR^);
  WriteLn('F = F2 ', F = F2);
  I := PR^;
  WriteLn('IInterface(F) = I ', IInterface(F) = I);
  WriteLn('Supports ', Supports(F, IFoo));
  WriteLn('F = nil ', F = nil);
  R := nil;
  WriteLn('R nil');
  WriteLn('Get ', F.Get);
  I := nil;
  F2 := nil;
  WriteLn('F2 nil');
  F := nil;
  WriteLn('F nil');
  R := Noted('b', 4);
  G := IFoo2(PR^);
  WriteLn('IFoo2 Get ', G.Get);
  G := nil;
  TakeFoo(IFoo(PR^));
  WriteLn('after TakeFoo');
  R := nil;
  WriteLn('R nil');
  F := IFoo(PR^);
  WriteLn('nil reference ', F = nil);
  F := IFoo(GetRI());
  WriteLn('GetRI() ', F.Get);
  F := nil;
  WriteLn('F nil');
  F := IFoo(GetRI);
  WriteLn('GetRI ', F.Get);
  F := nil;
  WriteLn('F nil');
  P := NotedShow('p');
  PP := @P;
  Sh := IShow(PP^);
  Sh.Show(7);
  P := nil;
  WriteLn('P nil');
  Sh := nil;
  WriteLn('Sh nil');
  S := function(const S: string; N: Integer): string begin Result := S + IntToStr(N); end;
  PS := @S;
  T := IText(PS^);
  WriteLn('Text ', T.Text('x', 9));
  WriteLn('end');
end;

begin
  Casts;
  WriteLn('done');
end.

(* Output:
Get 3
F = F2 TRUE
IInterface(F) = I TRUE
Supports FALSE
F = nil FALSE
R nil
Get 3
F2 nil
a freed
F nil
IFoo2 Get 4
TakeFoo 4
after TakeFoo
b freed
R nil
nil reference TRUE
GetRI() 5
F nil
GetRI 5
F nil
Show 7
P nil
p freed
Sh nil
Text x9
end
g freed
g freed
done
*)
