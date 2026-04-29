---
name: Ad Manager Design System
colors:
  surface: '#f9f9ff'
  surface-dim: '#d8d9e3'
  surface-bright: '#f9f9ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f2f3fd'
  surface-container: '#ecedf7'
  surface-container-high: '#e6e8f2'
  surface-container-highest: '#e0e2ec'
  on-surface: '#191c23'
  on-surface-variant: '#414754'
  inverse-surface: '#2d3038'
  inverse-on-surface: '#eff0fa'
  outline: '#727785'
  outline-variant: '#c1c6d6'
  surface-tint: '#005bc0'
  primary: '#005bbf'
  on-primary: '#ffffff'
  primary-container: '#1a73e8'
  on-primary-container: '#ffffff'
  inverse-primary: '#adc7ff'
  secondary: '#006e2c'
  on-secondary: '#ffffff'
  secondary-container: '#86f898'
  on-secondary-container: '#00722f'
  tertiary: '#9e4300'
  on-tertiary: '#ffffff'
  tertiary-container: '#c55500'
  on-tertiary-container: '#0e0200'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d8e2ff'
  primary-fixed-dim: '#adc7ff'
  on-primary-fixed: '#001a41'
  on-primary-fixed-variant: '#004493'
  secondary-fixed: '#89fa9b'
  secondary-fixed-dim: '#6ddd81'
  on-secondary-fixed: '#002108'
  on-secondary-fixed-variant: '#005320'
  tertiary-fixed: '#ffdbcb'
  tertiary-fixed-dim: '#ffb691'
  on-tertiary-fixed: '#341100'
  on-tertiary-fixed-variant: '#783100'
  background: '#f9f9ff'
  on-background: '#191c23'
  surface-variant: '#e0e2ec'
  bg-basic: '#F8F9FA'
  bg-ai: '#202124'
  surface-ai-input: '#2D2E31'
  status-emerald: '#34A853'
  border-subtle: '#DADCE0'
  text-primary-dark: '#202124'
  text-primary-light: '#FFFFFF'
typography:
  display:
    fontFamily: Inter
    fontSize: 32px
    fontWeight: '600'
    lineHeight: 40px
    letterSpacing: -0.02em
  headline-md:
    fontFamily: Inter
    fontSize: 24px
    fontWeight: '600'
    lineHeight: 32px
  headline-sm:
    fontFamily: Inter
    fontSize: 20px
    fontWeight: '500'
    lineHeight: 28px
  body-lg:
    fontFamily: Inter
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  body-md:
    fontFamily: Inter
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  label-md:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.01em
  mono-data:
    fontFamily: Inter
    fontSize: 13px
    fontWeight: '400'
    lineHeight: 18px
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  unit: 4px
  container-margin: 24px
  gutter: 16px
  nav-height: 64px
  sidebar-width: 240px
---

# Ad Management Software Design System

## Core Concept
A functional, clean interface for managing advertising campaigns, featuring two distinct modes: a traditional **Basic Mode** and an immersive **AI Mode**.

## Visual Direction
- **Style**: Modern, professional, and data-centric.
- **Colors**:
  - **Primary**: Deep Blue (#1A73E8) for actions and navigation.
  - **Background**: Light Gray (#F8F9FA) for Basic Mode; Dark Slate (#202124) for AI Mode.
  - **Accent**: Emerald Green (#34A853) for status and "AI" highlights.
- **Typography**: Clean sans-serif (Inter or Roboto) for readability.

## Layout & Components
- **Top Navigation Bar**:
  - Left: Logo and App Name.
  - Center: Mode Switcher (Toggle between "Basic" and "AI").
  - Right: Settings Icon (entry to Configuration).
- **Basic Mode Content**: Standard dashboard/form layout with sidebar navigation, data tables, and action buttons.
- **AI Mode Content**: Full-screen conversational interface with a central chat window and input area.
- **Settings Page**: A clean, single-column form layout for tool configuration.

## Interaction
- Mode switching should feel distinct. Basic Mode is structured and bright; AI Mode is fluid and dark.
- The Settings entry point is always accessible in the top bar.