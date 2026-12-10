import type { ReactElement } from 'react'
import { Navigate, type RouteObject } from 'react-router-dom'
import {
  Building2,
  ClipboardList,
  LayoutDashboard,
  type LucideIcon,
  ReceiptText,
  Users,
  Wrench,
} from 'lucide-react'
import type { UserRole } from '../../shared/infrastructure/auth/sessionStorage'
import { WorkspaceHome } from './WorkspaceHome'
import { HomePage } from '../../features/home/pages/HomePage'
import { LoginPage } from '../../features/auth/pages/LoginPage'
import { AcceptInvitationPage } from '../../features/auth/pages/AcceptInvitationPage'
import { DashboardPage } from '../../features/dashboard/pages/DashboardPage'
import { PropertiesPage } from '../../features/properties/pages/PropertiesPage'
import { TenantsPage } from '../../features/tenants/pages/TenantsPage'
import { TicketsPage } from '../../features/maintenance/pages/TicketsPage'
import { ContractsPage } from '../../features/contracts/pages/ContractsPage'
import { PaymentsPage } from '../../features/payments/pages/PaymentsPage'
import { RootLayout } from '../layouts/RootLayout'
import { WorkspaceLayout } from '../layouts/WorkspaceLayout'
import { ProtectedRoute } from './ProtectedRoute'

export interface WorkspaceRouteItem {
  path: string
  label: string
  icon: LucideIcon
  roles: readonly UserRole[]
  element: ReactElement
}

export const workspaceRoutes: readonly WorkspaceRouteItem[] = [
  {
    path: 'resumen',
    label: 'Resumen',
    icon: LayoutDashboard,
    roles: ['OWNER'],
    element: <DashboardPage />,
  },
  {
    path: 'propiedades',
    label: 'Propiedades',
    icon: Building2,
    roles: ['OWNER'],
    element: <PropertiesPage />,
  },
  {
    path: 'inquilinos',
    label: 'Inquilinos',
    icon: Users,
    roles: ['OWNER'],
    element: <TenantsPage />,
  },
  {
    path: 'contratos',
    label: 'Contratos',
    icon: ClipboardList,
    roles: ['OWNER', 'TENANT'],
    element: <ContractsPage />,
  },
  {
    path: 'pagos',
    label: 'Pagos',
    icon: ReceiptText,
    roles: ['OWNER', 'TENANT'],
    element: <PaymentsPage />,
  },
  {
    path: 'mantenimiento',
    label: 'Mantenimiento',
    icon: Wrench,
    roles: ['OWNER', 'TENANT'],
    element: <TicketsPage />,
  },
]

export const routes: RouteObject[] = [
  {
    element: <RootLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'login', element: <LoginPage /> },
      { path: 'aceptar-invitacion', element: <AcceptInvitationPage /> },
      {
        element: <ProtectedRoute />,
        children: [
          {
            element: <WorkspaceLayout />,
            children: [
              { index: true, element: <WorkspaceHome /> },
              ...workspaceRoutes.map((route) => ({
                path: route.path,
                element: <ProtectedRoute roles={route.roles}>{route.element}</ProtectedRoute>,
              })),
            ],
          },
        ],
      },
      {
        path: '*',
        element: (
          <Navigate
            replace
            to="/"
          />
        ),
      },
    ],
  },
]
