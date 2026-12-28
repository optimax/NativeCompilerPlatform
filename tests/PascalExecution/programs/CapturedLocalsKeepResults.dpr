program CapturedLocalsKeepResults;
{ A call's interface result assigned to a local, a value parameter or an inline variable that an anonymous method
  captures, and to a local of the routine around, assigned in an anonymous method or a nested routine, kept in a hidden
  local until the routine's end, the last made first, as dcc64 37.0 keeps it, where npas assigned it directly until
  TO-DO-PAS "Native Pascal: A Local an Anonymous Method Captures Assigned a Call's Result"; a local only a nested routine
  uses, or none, takes it directly. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  INamed = interface
    ['{0B3F7B9E-6C61-4E0F-9E43-1F2E3D4C5B6A}']
    function Value: Integer;
  end;
  TNamed = class(TInterfacedObject, INamed)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Value: Integer;
  end;

constructor TNamed.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNamed.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function TNamed.Value: Integer;
begin
  Result := 1;
end;

function GetNamed(const Name: string): INamed;
begin
  Result := TNamed.Create(Name);
end;

procedure Captured;
var
  I: INamed;
  P: TProc;
begin
  I := GetNamed('a');
  P := procedure begin WriteLn('in P ', I.Value); end;
  I := GetNamed('b');
  P();
  I := nil;
  WriteLn('end of Captured');
end;

procedure CapturedParameter(I: INamed);
var
  P: TProc;
begin
  I := GetNamed('c');
  P := procedure begin WriteLn('in P ', I.Value); end;
  I := GetNamed('d');
  I := nil;
  WriteLn('end of CapturedParameter');
end;

procedure CapturedInline;
var
  P: TProc;
begin
  var I: INamed := GetNamed('e');
  P := procedure begin WriteLn('in P ', I.Value); end;
  I := GetNamed('f');
  I := nil;
  WriteLn('end of CapturedInline');
end;

procedure NestedOnly;
var
  I: INamed;

  procedure Use;
  begin
    WriteLn('in Use ', I.Value);
  end;

begin
  I := GetNamed('g');
  Use;
  I := GetNamed('h');
  I := nil;
  WriteLn('end of NestedOnly');
end;

procedure NotCaptured;
var
  I: INamed;
  P: TProc;
begin
  I := GetNamed('i');
  P := procedure begin WriteLn('in P'); end;
  I := GetNamed('j');
  I := nil;
  WriteLn('end of NotCaptured');
end;

function CapturedFunction: Integer;
var
  I: INamed;
  F: TFunc<Integer>;
begin
  I := GetNamed('k');
  F := function: Integer begin Result := I.Value; end;
  Result := F();
  I := nil;
  WriteLn('end of CapturedFunction');
end;

procedure InsideAnonymous;
var
  I: INamed;
  P: TProc;
begin
  P := procedure
    begin
      I := GetNamed('m');
      I := GetNamed('n');
      WriteLn('end of P');
    end;
  P();
  WriteLn('after P');
  I := nil;
  P := nil;
  WriteLn('end of InsideAnonymous');
end;

procedure InNested;
var
  I: INamed;

  procedure Assign;
  begin
    I := GetNamed('o');
    I := GetNamed('p');
    WriteLn('end of Assign');
  end;

begin
  Assign;
  WriteLn('after Assign');
  I := nil;
  WriteLn('end of InNested');
end;

procedure InNestedCaptured;
var
  I: INamed;
  P: TProc;

  procedure Assign;
  begin
    I := GetNamed('q');
    I := GetNamed('r');
    WriteLn('end of Assign');
  end;

begin
  P := procedure begin WriteLn('in P'); if I <> nil then WriteLn('set'); end;
  Assign;
  WriteLn('after Assign');
  I := nil;
  WriteLn('end of InNestedCaptured');
end;

begin
  Captured;
  CapturedParameter(nil);
  CapturedInline;
  NestedOnly;
  NotCaptured;
  CapturedFunction;
  InsideAnonymous;
  InNested;
  InNestedCaptured;
  WriteLn('end');
end.

(* Output:
in P 1
end of Captured
b freed
a freed
end of CapturedParameter
d freed
c freed
end of CapturedInline
f freed
e freed
in Use 1
g freed
h freed
end of NestedOnly
i freed
j freed
end of NotCaptured
end of CapturedFunction
k freed
end of P
m freed
after P
n freed
end of InsideAnonymous
end of Assign
o freed
after Assign
p freed
end of InNested
end of Assign
q freed
after Assign
r freed
end of InNestedCaptured
end
*)
