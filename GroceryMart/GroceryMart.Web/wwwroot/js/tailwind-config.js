tailwind.config = {
  theme: {
    extend: {
      colors: {
        primary: { DEFAULT: '#2a6444', light: '#e8f4ed', dark: '#1f4d34' },
        surface: '#f7f5f0',
        card: '#ffffff',
        border: '#dedad2',
        danger: '#dc2626',
        warning: '#d97706'
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif']
      },
      keyframes: {
        'fade-in': { from: { opacity: '0' }, to: { opacity: '1' } },
        'slide-up': {
          from: { opacity: '0', transform: 'translateY(16px)' },
          to: { opacity: '1', transform: 'translateY(0)' }
        },
        'bounce-once': {
          '0%, 100%': { transform: 'scale(1)' },
          '50%': { transform: 'scale(1.4)' }
        },
        loader: {
          '0%': { width: '0%' },
          '70%': { width: '80%' },
          '100%': { width: '95%' }
        }
      },
      animation: {
        'fade-in': 'fade-in 0.4s ease-out both',
        'slide-up': 'slide-up 0.5s ease-out both',
        'bounce-once': 'bounce-once 0.4s ease-in-out 1',
        loader: 'loader 2s ease-out forwards'
      }
    }
  }
};
