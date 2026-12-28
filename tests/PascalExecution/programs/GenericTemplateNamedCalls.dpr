program GenericTemplateNamedCalls;
{ A TFunc<T> named without parentheses where a generic routine wants a value of its type parameter, which dcc64 37.0 calls
  (TO-DO-PAS "Native Pascal: A TFunc<T> Named Without Parentheses Called in a Generic Routine, as dcc64";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 2): assigned to Result and to a local, given to
  Exit, to a template's value and const parameters and to a TProc<T>'s call, chosen beside a value, read from a local of the
  type; through the templates at an Integer, a string and a record holding a string, through the frontend's instances at a
  WideString, a record of 8 bytes holding a string given to a const parameter, a Native Pascal interface given to one, and in a
  generic class's method and a class constraint's routine. dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TNamed = record S: string; N: Integer; end;
  TShort = record S: string; end;

  IShape = interface
    function Name: string;
  end;

  TShape = class(TInterfacedObject, IShape)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

  TItem = class
    N: Integer;
  end;

  TU = class
    class function Get<T>(const F: TFunc<T>): T; static;
    class function GetV<T>(F: TFunc<T>): T; static;
    class function Twice<T>(const F: TFunc<T>): T; static;
    class function ExitIt<T>(const F: TFunc<T>): T; static;
    class procedure Show<T>(const A: T); static;
    class procedure ShowV<T>(A: T); static;
    class procedure Pass<T>(const F: TFunc<T>); static;
    class procedure Fed<T>(const F: TFunc<T>; const P: TProc<T>); static;
    class function Chosen<T>(const F: TFunc<T>; const A: T): T; static;
    class function Local<T>(const F: TFunc<T>): T; static;
    class function Size<T>(const A: T): Integer; static;
    class function Made<T: class>(const F: TFunc<T>): T; static;
  end;

  TBox<T> = class
    F: TFunc<T>;
    function Get: T;
  end;

constructor TShape.Create(const AName: string);
begin
  FName := AName;
  WriteLn('shape ', FName, ' made');
end;

destructor TShape.Destroy;
begin
  WriteLn('shape ', FName, ' freed');
  inherited;
end;

function TShape.Name: string;
begin
  Result := FName;
end;

class function TU.Get<T>(const F: TFunc<T>): T;
begin
  Result := F;
end;

class function TU.GetV<T>(F: TFunc<T>): T;
begin
  Result := F;
end;

class function TU.Twice<T>(const F: TFunc<T>): T;
var
  X: T;
begin
  X := F;
  Result := X;
end;

class function TU.ExitIt<T>(const F: TFunc<T>): T;
begin
  Exit(F);
end;

class procedure TU.Show<T>(const A: T);
begin
  WriteLn('show ', SizeOf(A));
end;

class procedure TU.ShowV<T>(A: T);
begin
  WriteLn('showv ', SizeOf(A));
end;

class procedure TU.Pass<T>(const F: TFunc<T>);
begin
  TU.Show<T>(F);
  ShowV<T>(F);
  WriteLn('size ', Size<T>(F));
end;

class procedure TU.Fed<T>(const F: TFunc<T>; const P: TProc<T>);
begin
  P(F);
end;

class function TU.Chosen<T>(const F: TFunc<T>; const A: T): T;
begin
  if Assigned(F) then Result := F else Result := A;
end;

class function TU.Local<T>(const F: TFunc<T>): T;
var
  G: TFunc<T>;
begin
  G := F;
  Result := G;
end;

class function TU.Size<T>(const A: T): Integer;
begin
  Result := SizeOf(A);
end;

class function TU.Made<T>(const F: TFunc<T>): T;
begin
  Result := F;
end;

function TBox<T>.Get: T;
begin
  Result := F;
end;

function Seven: Integer;
begin
  WriteLn('seven called');
  Result := 7;
end;

function Text: string;
begin
  WriteLn('text called');
  Result := 'abc';
end;

function Named: TNamed;
begin
  WriteLn('named called');
  Result.S := 'nm';
  Result.N := 3;
end;

function Wide: WideString;
begin
  WriteLn('wide called');
  Result := 'wd';
end;

function Short: TShort;
begin
  WriteLn('short called');
  Result.S := 'sh';
end;

function Shape: IShape;
begin
  WriteLn('shape called');
  Result := TShape.Create('one');
end;

function Item: TItem;
begin
  WriteLn('item called');
  Result := TItem.Create;
  Result.N := 9;
end;

procedure ShowGot(S: string);
begin
  WriteLn('got ', S);
end;

procedure Interfaces;
var
  I: IShape;
begin
  I := TU.Get<IShape>(Shape);
  WriteLn(I.Name);
  I := TU.Chosen<IShape>(Shape, nil);
  WriteLn(I.Name);
  I := nil;
  WriteLn('interfaces done');
end;

var
  I: Integer;
  S: string;
  N: TNamed;
  W: WideString;
  H: TShort;
  O: TItem;
  B: TBox<string>;
begin
  I := TU.Get<Integer>(Seven);
  WriteLn(I);
  S := TU.Get<string>(Text);
  WriteLn(S);
  N := TU.Get<TNamed>(Named);
  WriteLn(N.S, ' ', N.N);
  I := TU.GetV<Integer>(Seven);
  WriteLn(I);
  S := TU.GetV<string>(Text);
  WriteLn(S);
  I := TU.Twice<Integer>(Seven);
  WriteLn(I);
  S := TU.Twice<string>(Text);
  WriteLn(S);
  N := TU.Twice<TNamed>(Named);
  WriteLn(N.S, ' ', N.N);
  I := TU.ExitIt<Integer>(Seven);
  WriteLn(I);
  S := TU.ExitIt<string>(Text);
  WriteLn(S);
  TU.Pass<Integer>(Seven);
  TU.Pass<string>(Text);
  TU.Pass<TNamed>(Named);
  TU.Fed<string>(Text, ShowGot);
  TU.Fed<Integer>(Seven, procedure(A: Integer) begin WriteLn('fed ', A); end);
  I := TU.Chosen<Integer>(Seven, 4);
  WriteLn(I);
  I := TU.Chosen<Integer>(nil, 4);
  WriteLn(I);
  S := TU.Chosen<string>(nil, 'none');
  WriteLn(S);
  S := TU.Local<string>(Text);
  WriteLn(S);
  W := TU.Get<WideString>(Wide);
  WriteLn(W);
  W := TU.Chosen<WideString>(Wide, 'x');
  WriteLn(W);
  H := TU.Chosen<TShort>(Short, H);
  WriteLn(H.S);
  H := TU.ExitIt<TShort>(Short);
  WriteLn(H.S);
  Interfaces;
  O := TU.Made<TItem>(Item);
  WriteLn(O.N);
  O.Free;
  B := TBox<string>.Create;
  B.F := Text;
  WriteLn(B.Get);
  B.Free;
  WriteLn('end');
end.

(* Output:
seven called
7
text called
abc
named called
nm 3
seven called
7
text called
abc
seven called
7
text called
abc
named called
nm 3
seven called
7
text called
abc
seven called
show 4
seven called
showv 4
size seven called
4
text called
show 8
text called
showv 8
size text called
8
named called
show 16
named called
showv 16
size named called
16
text called
got abc
seven called
fed 7
seven called
7
4
none
text called
abc
wide called
wd
wide called
wd
short called
sh
short called
sh
shape called
shape one made
one
shape called
shape one made
shape one freed
one
shape one freed
interfaces done
item called
9
text called
abc
end
*)
