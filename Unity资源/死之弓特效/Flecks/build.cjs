// 离线生成四阶射出与命中 Fleck。Node 依赖 @resvg/resvg-js 2.6.2。
// 在本目录执行 node build.cjs，首个参数可指定 PNG 的输出目录。
const { Resvg } = require('@resvg/resvg-js')
const fs = require('node:fs')
const path = require('node:path')
const out = process.argv[2] || path.resolve(__dirname, '../../../鼠鼠收尾人们目前已到245679协会/1.7/Textures/Trk/ShiBow')
fs.mkdirSync(out, { recursive: true })

// 每格约 140 至 180 像素，画布中心为触发点，正 X 指向弹道前方。
function render(name, parts) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="512" height="320" viewBox="-256 -160 512 320">
    <defs>
      <radialGradient id="bloom">
        <stop stop-color="#ff4940"/><stop offset=".19" stop-color="#ff0804" stop-opacity=".94"/>
        <stop offset=".5" stop-color="#ee0010" stop-opacity=".45"/><stop offset="1" stop-color="#a00008" stop-opacity="0"/>
      </radialGradient>
      <linearGradient id="trail">
        <stop stop-color="#51000a" stop-opacity="0"/><stop offset=".48" stop-color="#b3000b"/>
        <stop offset=".72" stop-color="#ff2515"/><stop offset="1" stop-color="#ff0600" stop-opacity=".25"/>
      </linearGradient>
      <filter id="glow" x="-40%" y="-60%" width="180%" height="220%"><feGaussianBlur stdDeviation="3"/></filter>
    </defs>
    <g filter="url(#glow)" opacity=".75">${parts}</g>${parts}
  </svg>`
  fs.writeFileSync(path.join(out, name + '.png'), new Resvg(svg).render().asPng())
}
const bloom = (w,h,opacity) => `<ellipse rx="${w}" ry="${h}" fill="url(#bloom)" opacity="${opacity}"/>`
const shape = (points, fill, opacity = 1) => `<path d="${points}" fill="${fill}" opacity="${opacity}"/>`
const turn = (angle,body) => `<g transform="rotate(${angle})">${body}</g>`
const ray = (angle,length,width,fill,opacity = 1) =>
  turn(angle,shape(`M-9 0 L9 ${-width} L${length} 0 L6 ${width} Z`,fill,opacity))
const flick = (angle,x,len,w,y,fill) => turn(angle,
  shape(`M${x} ${y} l${len*.68} ${-w} l${len*.32} ${w} l${-len*.32} ${w} Z`,fill))

// 短时破风环，后掠的碎弧和向前伸展的发光细线。
let release = bloom(158,47,.82) + bloom(64,85,.64)
for (const side of [1,-1]) {
  release += `<g transform="scale(1 ${side})">` +
    shape('M-177 -66 Q51 -8 64 0 L-143 -10 L-31 -14 Z','url(#trail)',.82) +
    shape('M-48 -120 C35 -112 61 -33 44 0 L31 0 C41 -68 4 -108 -48 -120Z','#c90009',.86) +
    shape('M-23 -95 C2 -84 31 -53 32 -10 Q30 -76 -23 -95Z','#ff3627') +
    shape('M-81 -134 Q31 -135 53 -22 Q27 -130 -81 -134Z','#fc0808',.9) +
    shape('M32 -8 L-207 -44 L-36 -12 L-118 -28 Z','#f10006') +
    shape('M4 -1 L-125 -16 L-14 -8 Z','#ff422e') + '</g>'
}
for (let i=0;i<25;i++) {
  const angle = 180+(i%2 ? -1 : 1)*(3+i*23%36)
  release += flick(angle,42+(i*43)%135,6+i*19%32,.7+i%3*.5,(i*23%45)-22,i%3 ? '#ff2419' : '#ac000b')
}
release += ray(0,218,5,'#ff1610') + ray(0,189,2,'#ff9583') + ray(180,220,2,'#f10b09')
render('ShiRelease',release)

// 两个不同寿命的图层。透射光与中心亮点先消失，飞溅以同一中心继续扩散。
let embers = bloom(117,31,.67)
for (let i=0;i<16;i++) {
  const a = (i < 8 ? 0 : 180) + i*17%23-11
  embers += flick(a,31+(i*43)%130,16+i*19%54,1.1+i%3*.5,(i*31%43)-21,i%3 ? '#fa0703' : '#96000c')
}
for (let i=0;i<17;i++)
  embers += flick(i*137.51,42+(i*31)%80,5+i*3%15,1+i%3*.5,0,i%2 ? '#ff1208' : '#cf0007')
for (const a of [-37,56,143,221])
  embers += turn(a,shape('M-16 0 Q24 -18 78 -3 L31 -6 L44 -2 L18 -3 Z','#940009',.91))
render('ShiEmbers',embers)

let hit = bloom(207,43,1) + bloom(84,90,.96)
for(const [a,l,w] of [[-25,117,10],[18,93,6],[173,173,10],[202,134,7],[118,118,6],[296,126,5],[246,76,8],[68,97,5]])
  hit += ray(a,l,w,'#d60008') + ray(a+2,l*.86,w*.46,'#ff3822')
hit += shape('M-202 0 L-47 -6 L-105 -18 L-20 -10 L-34 -23 L-7 -8 L67 -15 L32 -6 L194 0 L30 8 L97 12 L5 9 L-40 24 L-23 8 Z','#ff2818')
for (const [a,l,w] of [[0,243,4],[180,232,4],[-65,135,2.5],[115,130,2.5],[-13,127,2],[168,150,1.9]])
  hit += ray(a,l,w,'#ff7867') + ray(a,l*.94,w*.44,'#ffe4c7')
hit += bloom(38,24,.83) + shape('M-113 0 Q-6 -3 9 -19 Q7 -4 94 0 Q7 4 -8 18 Q-6 2 -113 0','#fff2df')
render('ShiImpact',hit)
