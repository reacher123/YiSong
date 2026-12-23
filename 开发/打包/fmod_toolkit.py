"""Importer-only compatibility shim; no FMOD runtime is needed or distributed.

UnityPy imports its AudioClip converter eagerly. This preparation pipeline reads
animation/images through UnityPy and uses the independently bundled vgmstream
decoder for Wwise banks; it never calls the converter below.
"""
def raw_to_wav(*args, **kwargs):
    raise RuntimeError('此离线读取器不支持 FMOD AudioClip 转换；Wwise 音效由 vgmstream 读取。')
