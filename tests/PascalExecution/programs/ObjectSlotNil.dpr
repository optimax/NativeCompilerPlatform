program ObjectSlotNil;
{ C#'s System.Object, HNIR's object slot (Documents\architecture\pascal-csharp-across-draft.md, section 8.7), compared with nil
  (TO-DO-PAS "Native Pascal: A System.&Object Compared With nil"): = and <> of nil, on either side, and Assigned, by identity,
  nil being no value, as C#'s == of object and null compares: a global never assigned, a local, a parameter and a field,
  holding nothing, an object of a Pascal class, a string and a boxed Integer; beside an object and beside another
  System.Object by identity too. The platform's rules, which dcc64 has no counterpart of: the program names the core's
  namespace System (uses NativeCore.System) for System.&Object, which PascalExecution's builds take from the core's cache, as
  npas does. }

{$APPTYPE CONSOLE}

uses
  NativeCore.System;

type
  TThing = class
  end;

  THolder = class
    Held: System.&Object;
  end;

var
  O, P: System.&Object;
  T: TThing;
  H: THolder;

function Given(const X: System.&Object): string;
begin
  if X = nil then Result := 'nil' else Result := 'held';
  if Assigned(X) <> (nil <> X) then Result := Result + '?';
end;

procedure Local;
var
  L: System.&Object;
begin
  L := nil;
  WriteLn('local ', L = nil, ' ', Given(L));
  L := T;
  WriteLn('local ', L <> nil, ' ', Given(L));
end;

begin
  WriteLn(O = nil, ' ', O <> nil, ' ', nil = O, ' ', nil <> O, ' ', Assigned(O));
  T := TThing.Create;
  O := T;
  P := T;
  WriteLn(O = nil, ' ', O <> nil, ' ', nil = O, ' ', nil <> O, ' ', Assigned(O));
  WriteLn(O = T, ' ', T = O, ' ', O = P, ' ', O <> P);
  P := nil;
  WriteLn(O = P, ' ', O <> P, ' ', P = nil, ' ', Assigned(P));
  Local;
  H := THolder.Create;
  WriteLn('field ', H.Held = nil, ' ', Given(H.Held));
  H.Held := O;
  WriteLn('field ', H.Held <> nil, ' ', Given(H.Held));
  H.Held := nil;
  O := nil;
  H.Free;
  T.Free;
  O := 'text';
  WriteLn('string ', O = nil, ' ', Assigned(O), ' ', Given(O));
  O := 42;
  WriteLn('boxed ', O = nil, ' ', Assigned(O), ' ', Given(O));
  if O <> nil then O := nil;
  WriteLn(O = nil, ' ', Given(O));
end.

(* Output:
TRUE FALSE TRUE FALSE FALSE
FALSE TRUE FALSE TRUE TRUE
TRUE TRUE TRUE FALSE
FALSE TRUE TRUE FALSE
local TRUE nil
local TRUE held
field TRUE nil
field TRUE held
string FALSE TRUE held
boxed FALSE TRUE held
TRUE nil
*)
