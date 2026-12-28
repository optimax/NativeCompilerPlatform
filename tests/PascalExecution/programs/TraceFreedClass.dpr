program TraceFreedClass;
{ --trace's report of a freed class object's class read (TO-DO-PAS "Native Pascal: --trace's Reports of a Freed Object's Class
  Method and a Freed Interface's Counting"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the
  program calls a virtual class method or a static one through a freed object, or reads its ClassName, ClassType, InheritsFrom
  or InstanceSize, each of which reads the object's class, which a build with --trace reports where it happens, before it reads
  the class, and ends with exit code 223 (0xDF), the report the last line of its standard error (its (* Traced: … *) comments).
  ClassType reads the class in TObject.ClassType, which the report names. `is` and `as` of a freed object stay unchecked, as
  the amendment says. Run without arguments, it uses each object before it frees it. Output's buffer is flushed before the use,
  as the report ends the program at once, without the finalization that writes the buffer out where the standard output is
  no console. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TNode = class
  public
    Value: Integer;
    constructor Create(AValue: Integer);
    destructor Destroy; override;
    class function Named: string; virtual;
    class function Plain: string;
  end;

  TLeaf = class(TNode)
  public
    class function Named: string; override;
  end;

constructor TNode.Create(AValue: Integer);
begin
  inherited Create;
  Value := AValue;
end;

destructor TNode.Destroy;
begin
  WriteLn('destroy ', Value);
  inherited Destroy;
end;

class function TNode.Named: string;
begin
  Result := 'node';
end;

class function TNode.Plain: string;
begin
  Result := 'plain ' + ClassName;
end;

class function TLeaf.Named: string;
begin
  Result := 'leaf';
end;

procedure Release(Node: TNode);
begin
  Node.Free;
end;

procedure Freed;
begin
  WriteLn('freed');
  Flush(Output);
end;

procedure VirtualClassMethod;
var
  A, B: TNode;
begin
  A := TLeaf.Create(1);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.Named);
end;

procedure StaticClassMethod;
var
  A, B: TNode;
begin
  A := TLeaf.Create(2);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.Plain);
end;

procedure NameRead;
var
  A, B: TNode;
begin
  A := TLeaf.Create(3);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.ClassName);
end;

procedure TypeRead;
var
  A, B: TNode;
begin
  A := TLeaf.Create(4);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.ClassType = TLeaf);
end;

procedure Inherits;
var
  A, B: TNode;
begin
  A := TLeaf.Create(5);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.InheritsFrom(TNode));
end;

procedure SizeRead;
var
  A, B: TNode;
begin
  A := TLeaf.Create(6);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.InstanceSize > 0);
end;

var
  Kind: string;
  N: TNode;
begin
  if ParamCount > 0 then
  begin
    Kind := ParamStr(1);
    if Kind = 'virtual-class-method' then VirtualClassMethod
    else if Kind = 'static-class-method' then StaticClassMethod
    else if Kind = 'class-name' then NameRead
    else if Kind = 'class-type' then TypeRead
    else if Kind = 'inherits-from' then Inherits
    else if Kind = 'instance-size' then SizeRead;
    WriteLn('not reported');
    ExitCode := 1;
    Exit;
  end;
  N := TLeaf.Create(7);
  WriteLn(N.Named, ' ', N.Plain, ' ', N.ClassName, ' ', N.ClassType = TLeaf, ' ', N.InheritsFrom(TNode), ' ',
    N.InstanceSize > 0, ' ', N is TLeaf);
  Release(N);
  WriteLn('used, then freed');
end.

(* Traced: virtual-class-method
destroy 1
freed
Class read on an object freed already in TraceFreedClass.VirtualClassMethod
*)

(* Traced: static-class-method
destroy 2
freed
Class read on an object freed already in TraceFreedClass.StaticClassMethod
*)

(* Traced: class-name
destroy 3
freed
Class read on an object freed already in TraceFreedClass.NameRead
*)

(* Traced: class-type
destroy 4
freed
Class read on an object freed already in System.TObject.ClassType
*)

(* Traced: inherits-from
destroy 5
freed
Class read on an object freed already in TraceFreedClass.Inherits
*)

(* Traced: instance-size
destroy 6
freed
Class read on an object freed already in TraceFreedClass.SizeRead
*)

(* Output:
leaf plain TLeaf TLeaf TRUE TRUE TRUE TRUE
destroy 7
used, then freed
*)
