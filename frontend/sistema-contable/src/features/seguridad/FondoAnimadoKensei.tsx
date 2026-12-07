import { useEffect, useRef } from 'react'
import imagenFondoKensei from '../../assets/nexora-fondo-original.png'

/** Anima destellos y puntos sobre el arte original, sin deformar sus ondas. */
export default function FondoAnimadoKensei() {
  const canvasRef = useRef<HTMLCanvasElement>(null)

  useEffect(() => {
    const canvas = canvasRef.current
    const context = canvas?.getContext('2d', { alpha: true })
    if (!canvas || !context) return

    const background = new Image()
    const maskCanvas = document.createElement('canvas')
    const maskContext = maskCanvas.getContext('2d', { willReadFrequently: true })
    const lightCanvas = document.createElement('canvas')
    const lightContext = lightCanvas.getContext('2d')

    let width = 0, height = 0, scale = 1, frame = 0, lastFrame = 0, running = true
    const particles = Array.from({ length: 46 }, (_, index) => {
      const seed = index * 137.508
      return { x: ((index * 67) % 101) / 101, y: .14 + ((index * 43) % 67) / 100, radius: .55 + (index % 4) * .22, phase: seed, speed: .34 + (index % 7) * .07 }
    })

    const rebuildWaveMask = () => {
      if (!maskContext || !background.complete || !background.naturalWidth || !width || !height) return
      maskCanvas.width = Math.max(1, Math.ceil(width)); maskCanvas.height = Math.max(1, Math.ceil(height))
      lightCanvas.width = maskCanvas.width; lightCanvas.height = maskCanvas.height
      maskContext.clearRect(0, 0, maskCanvas.width, maskCanvas.height)
      const cover = Math.max(width / background.naturalWidth, height / background.naturalHeight)
      const drawWidth = background.naturalWidth * cover, drawHeight = background.naturalHeight * cover
      maskContext.drawImage(background, (width - drawWidth) / 2, (height - drawHeight) / 2, drawWidth, drawHeight)
      try {
        const image = maskContext.getImageData(0, 0, maskCanvas.width, maskCanvas.height)
        const pixels = image.data
        for (let index = 0; index < pixels.length; index += 4) {
          const y = Math.floor(index / 4 / maskCanvas.width)
          const yRatio = y / maskCanvas.height
          const red = pixels[index], green = pixels[index + 1], blue = pixels[index + 2]
          const cyan = Math.max(0, blue - Math.max(red, green) * .72 - 16) / 130
          const white = Math.max(0, Math.min(red, green, blue) - 110) / 145
          // Keep the moving highlight on the middle ribbon; the other waves
          // and the floor retain the original still artwork.
          const topFade = Math.min(1, Math.max(0, (yRatio - .36) / .055))
          const bottomFade = Math.min(1, Math.max(0, (.76 - yRatio) / .055))
          const selectedWave = topFade * bottomFade
          pixels[index] = 135; pixels[index + 1] = 240; pixels[index + 2] = 255
          pixels[index + 3] = Math.round(Math.min(.82, Math.max(cyan * .78, white * .82)) * selectedWave * 255)
        }
        maskContext.putImageData(image, 0, 0)
      } catch { /* Si el navegador bloquea el filtro, permanecen los destellos animados. */ }
    }

    const resize = () => {
      const bounds = canvas.getBoundingClientRect()
      width = bounds.width; height = bounds.height
      scale = Math.min(window.devicePixelRatio || 1, 2)
      canvas.width = Math.max(1, Math.round(width * scale))
      canvas.height = Math.max(1, Math.round(height * scale))
      context.setTransform(scale, 0, 0, scale, 0, 0)
      rebuildWaveMask()
    }

    const draw = (timestamp: number) => {
      if (!running) return
      frame = requestAnimationFrame(draw)
      if (timestamp - lastFrame < 1000 / 60) return
      lastFrame = timestamp
      const time = timestamp / 1000
      context.clearRect(0, 0, width, height)
      context.globalCompositeOperation = 'screen'

      // A single slow highlight flows across one wave band. The source image
      // stays still and crisp; the other wave bands keep their original look.
      if (lightContext && maskCanvas.width && maskCanvas.height) {
        lightContext.clearRect(0, 0, width, height)
        lightContext.globalCompositeOperation = 'source-over'
        const bandWidth = Math.max(90, width * .14)
        const center = ((time * width * .115) % (width + bandWidth * 2)) - bandWidth
        const glow = lightContext.createLinearGradient(center - bandWidth, 0, center + bandWidth, 0)
        glow.addColorStop(0, 'rgba(0,190,255,0)')
        glow.addColorStop(.34, 'rgba(0,205,255,.28)')
        glow.addColorStop(.5, 'rgba(215,255,255,.78)')
        glow.addColorStop(.66, 'rgba(0,205,255,.28)')
        glow.addColorStop(1, 'rgba(0,190,255,0)')
        lightContext.fillStyle = glow
        lightContext.fillRect(0, 0, width, height)
        lightContext.globalCompositeOperation = 'destination-in'
        lightContext.drawImage(maskCanvas, 0, 0, width, height)
        lightContext.globalCompositeOperation = 'source-over'
        context.globalAlpha = .8
        context.drawImage(lightCanvas, 0, 0, width, height)
        context.globalAlpha = 1
      }

      context.shadowBlur = 0
      for (const particle of particles) {
        const driftX = Math.sin(time * particle.speed + particle.phase) * 4
        const driftY = Math.cos(time * particle.speed * .8 + particle.phase) * 5
        const twinkle = .2 + (Math.sin(time * (1.1 + particle.speed) + particle.phase) + 1) * .27
        const x = particle.x * width + driftX, y = particle.y * height + driftY
        context.beginPath()
        context.arc(x, y, particle.radius * 2, 0, Math.PI * 2)
        context.fillStyle = `rgba(67,196,255,${twinkle * .12})`
        context.fill()
        context.beginPath()
        context.arc(x, y, particle.radius, 0, Math.PI * 2)
        context.fillStyle = `rgba(235,255,255,${twinkle})`
        context.fill()
      }
      context.globalAlpha = 1
      context.globalCompositeOperation = 'source-over'
    }

    resize()
    const observer = new ResizeObserver(resize)
    observer.observe(canvas)
    background.onload = rebuildWaveMask
    background.src = imagenFondoKensei
    frame = requestAnimationFrame(draw)
    return () => { running = false; cancelAnimationFrame(frame); observer.disconnect() }
  }, [])

  return <canvas ref={canvasRef} className="fondo-animado-kensei" aria-hidden="true" />
}
