program NilClassInheritsFrom;

{ InheritsFrom of a nil class reference, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Nil Class's InheritsFrom"): the
  class compared with AClass, then its ancestors, so that nil inherits from nil and any other class reads its parent
  first, EAccessViolation; a class inherits from itself and its ancestors, not from nil or a descendant. A nil class's
  other class methods, and InheritsFrom through a nil object, raise EAccessViolation too. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TFoo = class
  end;

  TFooChild = class(TFoo)
  end;

procedure Show(const Name: string; C: TClass; A: TClass);
begin
  Write(Name, ' ');
  try
    WriteLn(C.InheritsFrom(A));
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
end;

var
  C: TClass;
  O: TObject;
begin
  Show('nil TObject', nil, TObject);
  Show('nil TFoo', nil, TFoo);
  Show('nil nil', nil, nil);
  Show('TFoo nil', TFoo, nil);
  Show('TFooChild TFoo', TFooChild, TFoo);
  Show('TFooChild TObject', TFooChild, TObject);
  Show('TFoo TFooChild', TFoo, TFooChild);
  Show('TObject TObject', TObject, TObject);
  C := nil;
  Write('typecast ');
  try
    WriteLn(TClass(nil).InheritsFrom(TObject));
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  O := nil;
  Write('object ');
  try
    WriteLn(O.InheritsFrom(TObject));
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  Write('parent ');
  try
    WriteLn(C.ClassParent = nil);
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  Write('name ');
  try
    WriteLn(C.ClassName);
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  Write('name is ');
  try
    WriteLn(C.ClassNameIs('X'));
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  Write('size ');
  try
    WriteLn(C.InstanceSize);
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  WriteLn('end');
end.
(* Output:
nil TObject raised EAccessViolation
nil TFoo raised EAccessViolation
nil nil TRUE
TFoo nil FALSE
TFooChild TFoo TRUE
TFooChild TObject TRUE
TFoo TFooChild FALSE
TObject TObject TRUE
typecast raised EAccessViolation
object raised EAccessViolation
parent raised EAccessViolation
name raised EAccessViolation
name is raised EAccessViolation
size raised EAccessViolation
end
*)
