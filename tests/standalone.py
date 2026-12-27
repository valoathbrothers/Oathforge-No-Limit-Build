"""Run only the offline check executable in a private Mono process, without a Unity player."""
import ctypes as c
import os
from pathlib import Path
import sys


def run(game, core):
    runtime = game / 'MonoBleedingEdge'
    managed = game / 'valheim_Data' / 'Managed'
    out = Path(__file__).resolve().parents[1] / 'build'
    check = (out / 'CheckSupport.exe').resolve(strict=True)
    for name in ('MONO_PATH', 'MONO_ENV_OPTIONS', 'MONO_CFG_DIR'):
        os.environ.pop(name, None)
    os.chdir(out)
    lib = c.CDLL(str(runtime / 'EmbedRuntime' / 'mono-2.0-bdwgc.dll'))
    ptr, string, integer = c.c_void_p, c.c_char_p, c.c_int

    def api(name, result, *args):
        f = getattr(lib, 'mono_' + name)
        f.restype, f.argtypes = result, args
        return f

    api('set_dirs', None, string, string)(bytes(managed), bytes(runtime / 'etc'))
    paths = b';'.join(bytes(p) for p in (out, core, managed))
    api('set_assemblies_path', None, string)(paths)
    api('config_parse', None, string)(None)
    domain = api('jit_init_version', ptr, string, string)(b'CheckSupport', b'v4.0.30319')
    if not domain:
        raise RuntimeError('Could not start the standalone Mono runtime')
    try:
        # Type initializers need the first three native bindings. Mono also
        # resolves random and time when compiling UpdateWear, but the isolated
        # branch must never call them.
        unexpected = []

        def unused(*args):
            unexpected.append(args)
            return 0.0

        bindings = {
            b'UnityEngine.Object::GetOffsetOfInstanceIDInCPlusPlusObject':
                c.CFUNCTYPE(integer)(lambda: 0),
            b'UnityEngine.Shader::PropertyToID_Injected':
                c.CFUNCTYPE(integer, ptr)(lambda name: 1),
            b'UnityEngine.Quaternion::Internal_ToEulerRad_Injected':
                c.CFUNCTYPE(None, ptr, ptr)(lambda identity, result: c.memset(result, 0, 12)),
            b'UnityEngine.Random::Range':
                c.CFUNCTYPE(c.c_float, c.c_float, c.c_float)(unused),
            b'UnityEngine.Time::get_deltaTime':
                c.CFUNCTYPE(c.c_float)(unused),
            b'UnityEngine.Time::get_time':
                c.CFUNCTYPE(c.c_float)(unused),
        }
        for name, callback in bindings.items():
            api('add_internal_call', None, string, ptr)(name, callback)
        assembly = api('domain_assembly_open', ptr, ptr, string)(domain, bytes(check))
        if not assembly:
            raise RuntimeError('Could not load the check executable')
        args = (string * 2)(bytes(check), None)
        result = api('jit_exec', integer, ptr, ptr, integer, c.POINTER(string))(domain, assembly, 1, args)
        if unexpected:
            raise RuntimeError('Wear fixture reached native environment logic')
        return result
    finally:
        api('jit_cleanup', None, ptr)(domain)


if __name__ == '__main__':
    sys.exit(run(*(Path(p).resolve(strict=True) for p in sys.argv[1:])))
