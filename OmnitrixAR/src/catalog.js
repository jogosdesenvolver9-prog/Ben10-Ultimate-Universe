export const DEVICES = [
  { id: "classic", name: "Classic", subtitle: "PROTOTYPE SERIES", accent: 0x8cff5a, glow: 0x39f36b, shape: "round", status: "READY" },
  { id: "alien-force", name: "Alien Force", subtitle: "RECALIBRATED", accent: 0x52d5ff, glow: 0x18a9e8, shape: "sleek", status: "READY" },
  { id: "ultimatrix", name: "Ultimatrix", subtitle: "ULTIMATE SYSTEM", accent: 0xffa64d, glow: 0xff6a20, shape: "angular", status: "READY" },
  { id: "omniverse", name: "Omniverse", subtitle: "OMNI-CORE", accent: 0x72ffb0, glow: 0x1de28a, shape: "segmented", status: "READY" },
  { id: "prototype-x", name: "Prototype X", subtitle: "EXPERIMENTAL SHELL", accent: 0xa9a0ff, glow: 0x7d68ff, shape: "hex", status: "READY" }
];

export const ALIENS = [
  { id: "heatblast", name: "Heatblast", category: "elemental", description: "Entidade elemental de plasma e calor.", color: 0xff6b28, accent: 0xffd35a, archetype: "ember", size: 1.08 },
  { id: "wildmutt", name: "Wildmutt", category: "classic", description: "Forma quadrúpede com sensores orgânicos.", color: 0xe87834, accent: 0xffc078, archetype: "beast", size: 0.96 },
  { id: "diamondhead", name: "Diamondhead", category: "classic", description: "Estrutura mineral com placas cristalinas.", color: 0x44d9d3, accent: 0xb4ffff, archetype: "crystal", size: 1.1 },
  { id: "x-lr8", name: "XLR8", category: "classic", description: "Forma aerodinâmica de alta velocidade.", color: 0x22b8cc, accent: 0x9af8ff, archetype: "speed", size: 1.03 },
  { id: "greymatter", name: "Grey Matter", category: "classic", description: "Pequena forma alienígena de alta cognição.", color: 0x8d9a9d, accent: 0xe0f2e8, archetype: "small", size: 0.72 },
  { id: "fourarms", name: "Four Arms", category: "classic", description: "Estrutura robusta com quatro braços.", color: 0xd94b62, accent: 0xffb0ba, archetype: "strong", size: 1.16 },
  { id: "stinkfly", name: "Stinkfly", category: "classic", description: "Forma aérea com asas translúcidas.", color: 0x78c64e, accent: 0xd8ff83, archetype: "winged", size: 1.12 },
  { id: "ripjaws", name: "Ripjaws", category: "classic", description: "Forma aquática com nadadeiras e cauda.", color: 0x3ca5bc, accent: 0xa0f3ff, archetype: "aquatic", size: 1.04 },
  { id: "upgrade", name: "Upgrade", category: "tech", description: "Organismo tecno-orgânico de superfície fluida.", color: 0x172b2b, accent: 0x63ff9d, archetype: "tech", size: 1.0 },
  { id: "ghostfreak", name: "Ghostfreak", category: "classic", description: "Forma espectral com apêndices flutuantes.", color: 0xc7d4d8, accent: 0xa5fff0, archetype: "spectral", size: 1.06 }
];

export function getAlien(id) {
  return ALIENS.find(alien => alien.id === id) ?? ALIENS[0];
}

export function getDevice(id) {
  return DEVICES.find(device => device.id === id) ?? DEVICES[0];
}
